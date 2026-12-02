# Content round 14: faith, drink and the neighbours (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going until
i have no tokens". `python3 Tools/event_coverage.py` counted the events on the map by subject, and the fewest were faith (5),
drink (5), the neighbours (9) and prisoners (9) of 479. This round (prefix R14) adds twelve events for the first three: five
about faith, three about drink, four with the neighbours. Faith here is the colonists' own beliefs as the game has them
(Ideology's faiths, their rites, roles and conversion; without Ideology the plain prayers of the colony's people), never the gods:
the gods have their own frames, unseen, and stay out of the round. Everything is inside the frames that exist: events told from
data (`HappeningWorker_Setting`, through `HappeningWorker_R14`), the visitor at the gate, the couriers, the season away. No new
system, window, setting, mood, saved collection or `Sched` offset; no decree and no happening of the gods.

## The gaps, before and after

Counted by `python3 Tools/event_coverage.py` before the round and after it (`docs/review-events-council-2.md` rewritten with
`--write`).

| Events on the map | Before | After |
|---|---|---|
| By subject: faith, drink, neighbours | 5, 5, 9 | 10, 8, 13 |
| In play | 479 | 491 |
| An opening of their own for the age: tribal, medieval, industrial, spacer (all four) | 245, 242, 219, 218 (209) | 257, 254, 231, 230 (221) |
| Lines for a land: grassland, lake, caves, cliffs, crater | 2, 2, 2, 2, 2 | 12, 7, 5, 6, 5 |
| Lines for a land: forest, river, valley, hills, island, boreal, jungle | 4, 4, 3, 3, 3, 4, 6 | 6, 6, 6, 4, 4, 5, 7 |
| Crowding a season | weather in winter | weather in winter (none of the round's is a winter piece) |
| Near-duplicates, never true, an age with no opening | 14, 0, 0 | 14, 0, 0 (none of the round's) |

The subject is the tool's own rough sort, a word count over the label (three times), the openings and the answers' labels. Its
drink list is beer, ale, wine, mead, spirits, brew, drunk and the like, not "drink" itself, so the drink events' labels and lines
name what they are about in those words ("the morning after a drunken night", "a brew for the feast", "going to bed drunk"); the
neighbours' lines say "the neighbours' town" where they could have said only {FACTION}, which the tool reads past.

## The rules on every item

- **Trade-offs the game keeps, no mood.** `python3 Tools/impact_audit.py --filter R14`: events 36 answers, none flavour-only, thin,
  empty, promising more than they do, easy or dominated. No answer carries a mood (no `ThoughtDef`, no `DilemmaEffect_Thought`),
  so the mood balance is as the balance pass left it and `docs/balance-report.md` is not regenerated.
- **On the map, by the game's own mechanics.** Blueprints for the builders (a ritual spot, a gathering spot, an altar), the
  game's timetables (an hour of recreation), its roles (`Precept_Role.Assign`, the work the role rules out shown), its certainty
  and conversion (`Faiths.Sway`, `IdeoConversionAttempt`), its drug policies, work handed over by the work settings and put back
  (`AnswerShifts.HandOver`), bills first in line, couriers both ways (`Couriers.Exchange`, `DeliverTrip` with its letter held,
  `TakeFor`), colonists sent away on the game's own roads and home again (`SeasonAway`, a new kind `r14:away`), trees felled by
  the visitors (`DilemmaEffect_Felled`), a bed for the rest of the day (`DilemmaEffect_Rest`), work parties, visits that sit two
  people down at a table, gatherings at the place of the rites. Every walk goes through the play-out frame.
- **Harm.** Nothing hurts anyone by the round's own doing. The two answers that send colonists away (the neighbours' harvest, the
  hunt beside the colony) put them on the world's roads as any caravan, which the sheet names under the answer ("the roads and
  the weather are the world's own"), as the far errands of the world events do.
- **Every age.** Every event has a tribal, a medieval, an industrial and a spacer opening and one for any colony, and lines for
  three lands or more, the thinly written grassland, lake, caves, cliffs and crater first. The means are the colony's own: the
  ritual spot or an altar (of any mod's, the smallest it can build), a gathering spot without Ideology, any bench's soft drink.
- **Faith without Ideology.** The place for the rites, the hour for prayer and the guest of another faith each have a plain form
  ([plain] lines; a gathering spot instead of a ritual spot, everyone's evening hour instead of the believers', the guest praying
  in the way of their own people) and name a faith only in the [faith] lines. A role of the faith and two faiths side by side
  exist only with Ideology, so those two events come only with it (`mods`), as round 3's two faiths at one table does.
- **Text.** Event cards, messages and the interface in plain words. No god named, nothing by kin, no countdown, no em dash or
  exclamation mark, no he or she for a person named by a placeholder, no line that opens with a word the game fills in lower case.
- **Quiet Wonders' effects** where something shows, the game's own only when it showed nothing: build dust where a place for the
  rites is marked, a glint at the place where someone will pray and over the one named to a role, seed or dust at the feet of
  those home from the harvest or the hunt.
- **The full mod pool**, by what a thing is: any altar (`isAltar`, Ideology's small altar first, then the smallest of any mod's),
  any mod's shrine, ideogram or gathering spot counted as a place to pray; any drink with alcohol of any mod for the cask (the
  game's beer half the time, else Rim-Bees' or Vanilla Factions Expanded - Medieval 2's mead, its wine, Vanilla Brewing
  Expanded's gin and vodka, Alpha Crafts' sake and kvass and the rest at 40 silver a cup or less; never Alpha Memes' rum made from
  the dead or Vanilla Factions Expanded - Settlers' chemshine); any soft drink of any mod a bench of the colony's makes (Vanilla
  Brewing Expanded's tea, coffee and soda in the player's list); any raw plant food for the seed; the land's own game for the
  hunt's share, never a Pokémon; any role of any mod (Alpha Memes' master stylist, Vanilla Memes Expanded's commissar and
  merchant) but the leader's and the moral guide's, which have their own frames. `python3 Tools/poolcheck.py` is OK, and
  `python3 Tools/plainlist_audit.py --check` prints "plain list: OK".
- **The review of rounds 12 and 13, learnt from.** The place for the rites searches every hall to its end before the next, then
  open ground, and never goes into a cell, a room with a bed in it or one below freezing (only a room the colony eats or relaxes
  in, judged by what is in it as Rimfolk's other rooms are, or its throne room), nor onto a cell where a tree grows; the woodcutters never come while someone at home holds felling wrong, and their answer is greyed then; the
  hangover's work is handed over at once, by the game's work settings, and put back the next day; the seed lent is only taken
  once the courier who brings it back is on the way.
- **Shared waits.** The quarrel over faith shares the group `faith_clash` with the council's question when faiths clash
  (`Council_DlmFaith_Clash`), and the morning after shares `drink_day` with round 12's rule on drink, so the same quarrel or the
  same night's drinking never brings two letters.

---

## Twelve events on the map (R14-E1 to R14-E12)

`Defs/IncidentDefs/Rimfolk_Round14_Events.xml`; worker `HappeningWorker_R14`, readings `R14Events` and the effects in
`Source/ColonyCouncil/Happenings/Round14Events.cs`; rules in `R14Math` (`Happenings/Round14Math.cs`). Each is drawn by the
storyteller like Rimfolk's other events (chance 0.5 to 0.7), at most once in 30 to 60 days, and only while its trigger holds. How
often below is how often the trigger holds. The player's colony is read from their save (`Eastern Menistan.rws`, read as text with
Python, day 25): a jungle with no winter, five colonists of four faiths (Yun keeps the colony's own, Nationalism, which
disapproves of other faiths; Cait, McCoy and Gill each another), Ideology on, a party spot and no ritual spot or altar, no
brewery and no drink in store, about 54 corn of raw plant food, Yun with a bolt-action rifle at Shooting 6, McCoy holding
memories of a slight and a remark about faith, and on the calendar "the day the walls went up" kept with a bonfire.

### Faith

| | When | Answers, on the map | How often: the player's colony; a typical one |
|---|---|---|---|
| E1 a place for the rites | three grown or more; with Ideology's faiths, nowhere the game's rites can be held (no ritual spot, altar, ideogram or shrine); without them, no gathering spot or altar either; a free cell in a hall or near the middle | a spot for the rites marked in the hall (the game's ritual spot; a gathering spot without Ideology), free and at once; or a small altar (the smallest the colony can build, of the stuff it has most of) and B helps build it; or leave it | now: no ritual spot or altar stands, so once in the coming weeks, and never again once there is a place. Typical: an Ideology colony's first season, unless it marked one at the start; without Ideology, only a colony without a gathering spot |
| E2 an hour for prayer | a devout believer (with Ideology), the believers of that faith working through an evening hour (17, 18 or 19 o'clock), and a place to pray (the place for the rites, a gathering spot or a fire); without Ideology, three grown working through it | that hour becomes recreation in the believers' timetables from now on (an hour of work a day for each), and tonight they pray together at the place; or A alone keeps the hour and prays there tonight; or the work comes first | now: Yun (certainty 1) works through 17 to 19 o'clock and the party spot will do, so once in the next two months; once the hour is free it can't come for the same people. Typical: once or twice a year |
| E3 a guest of another faith | a visitor of a people at peace whose faith is not the colony's (with Ideology), and a place to pray; A speaks for the colony's faith (with Ideology), B would let them pray | B takes the guest to the place this evening to pray, then the guest sleeps by the gate (goodwill +5; a wavering colonist of another faith may be drawn a little toward the guest's, by the game's own certainty); or a hot meal and a night by the gate, the place kept for the colony (goodwill +2); or send them on | nearly every visitor: the world has some seventy faiths. At most once in 40 days. Typical the same |
| E4 a role of the faith left empty (Ideology) | a role of the colony's faith other than the leader and the moral guide nobody holds, and two believers at home who meet what it asks | A (the best at the role's skill) or B named to it by the game's own role, its powers with it and the work it rules out shown on the sheet; or leave it empty | not now: Yun is the only believer of the colony's faith. Typical: once early on in a colony of one faith, once more when a holder dies or leaves |
| E5 a quarrel over faith (Ideology) | two grown colonists of different faiths quarrelled in the last five days (the game's insult, slight or fight, Rimfolk's frictions), not while a palmer's blessing at one table holds | A (of the colony's faith when one of them is) sits down with B this evening and speaks for A's faith (the game's conversion: B may come round in time, or not); or the two sit down together and leave the faiths alone (their rivalry eased); or let them sort it out | now: McCoy's slight and faith remark are recent, so likely within the month; then at most once in 30 days, sharing a wait with the council's question when faiths clash. Typical: only in a colony of several faiths |

### Drink

| | When | Answers, on the map | How often: the player's colony; a typical one |
|---|---|---|---|
| E6 the morning after a drunken night | 7 to 12 o'clock, a grown colonist with the game's hangover (no longer drunk) in their working hours, their main work (the doctor's when someone needs tending and they are the best at it, else their first skilled work) and someone else who can do it | A to bed for the rest of the day and B takes A's work until tomorrow; or B takes the work and A cleans and hauls through the morning; or A gets on with it | not now: the colony has no drink. Typical: a few mornings a year in a colony that brews, after a party or a heavy evening; shares a wait with round 12's rule on drink |
| E7 a brew for the feast | a day of the colony's calendar kept with a feast, games or a bonfire one to three days ahead, less than a cup each of beer, wine, tea or the like in store, a people at peace | a cask (two cups a head, six to thirty) of their drink bought at its worth and 15% more, their courier brings it and takes the silver; or a soft drink (tea, coffee, soda of any mod) ordered at the colony's bench, first in line; or water | once a year, before "the day the walls went up", while the colony holds no drink. Typical: before most feast days in a colony that doesn't brew |
| E8 going to bed drunk | a grown colonist with the game's alcohol tolerance at a quarter or more, not addicted, whose policy allows drink for pleasure, and drink in store | a drug policy of their own with no drink for pleasure (the colony's own that is otherwise the same as theirs, else a copy of theirs named for them; review of round 14), what is on a schedule kept; or the one closest to them sits with them this evening; or leave it | not now. Typical: a heavy drinker in a brewing colony, once or twice a year |

### The neighbours

| | When | Answers, on the map | How often: the player's colony; a typical one |
|---|---|---|---|
| E9 hands for the neighbours | summer or autumn (and the endless summer), four grown or more, two growers free to go, a runner of a people at peace whose town is within a walker's reach | A and B (or A alone) walk out as caravans of one to the neighbours' town for two days of harvest, and come home each with 50 of their grain, practice in growing and their thanks (goodwill +4 each); or no hands to spare | any time of year in the jungle, when a people at peace with a town within reach sends a runner. Typical: once a summer or autumn |
| E10 the neighbours come to borrow | spring or summer (and the endless summer), 120 or more of one raw plant food in store, a visitor of a people at peace | 60 lent: carried out to the visitor now, 80 brought back by their courier about ten days on with a letter (goodwill +3); or 20 given (goodwill +4); or the colony needs its own | not now: the stores hold about 54 corn. Typical: most springs once the first harvest is in |
| E11 a hunt with the neighbours | a hunter at home good with a gun (Shooting 5 or more), who hunts and carries a ranged weapon, free to go; game on the land; a visitor of a people at peace; the land beside the colony within reach | A goes out with their hunters for two days on the land beside the colony and comes home with 50 meat of the land's own game, practice and their thanks (goodwill +4); or 30 meat from the stores given (goodwill +3); or not this time | when Yun hunts with her rifle and a visitor comes; at most once in 45 days. Typical: the same in any colony with a hunter |
| E12 the neighbours' woodcutters | six or more grown trees near the colony outside its home ground and zones, nobody at home who holds felling wrong, three woodcutters of a people at peace | the woodcutters fell trees just outside the home ground with their own axes and leave 40 logs by the stumps (goodwill +4); or 75 logs from the woodpile sold to them at their worth, carried out to them, the silver set down (goodwill +2); or the trees stay | the jungle around the colony is full of trees, and none of the four faiths holds felling wrong, so whenever such visitors come. Typical: forests and jungles often, deserts and tundra hardly ever |

## Measured

- `python3 Tools/event_coverage.py --check` passes; the counts above.
- `python3 Tools/impact_audit.py --filter R14`: events 12, answers 36, none flavour-only, thin, empty, promising more than it
  does, easy or dominated.
- `python3 Tools/playout_audit.py`: the round's effects in its list; four answers read and skipped (`Tools/playout_skips.txt`):
  the three plain refusals that set nothing going and the drug policy of one's own, which has nothing to walk out to.
- `python3 Tools/interaction_audit.py --open`: nothing open (the work handed over is the council's word, told as news).
- The def validator 0 errors; labelcheck, poolcheck, `plainlist_audit.py --check`, save estimate (`--strict`, no new saved
  collection: the loan's return rides on the couriers' own trips, the people sent away on the season away's own visits),
  almanaccheck all clean; nothing the DLL uses changed in 1.7. Tests: Round14Tests.

## Files

New: `Defs/IncidentDefs/Rimfolk_Round14_Events.xml`, `Languages/English/Keyed/Rimfolk_Round14_FaithDrinkNeighbours.xml`
(`CC_R14_*`), `Source/ColonyCouncil/Happenings/Round14Events.cs`, `Source/ColonyCouncil/Happenings/Round14Math.cs`,
`Tools/Tests/Round14Tests.cs`, this page.

Shared, appended: `Tools/Tests/Tests.csproj` (the math linked), `Tools/Tests/Program.cs` (the test registered),
`Tools/playout_audit.py` (the round's effects), `Tools/playout_skips.txt` (four answers), `Source/ColonyCouncil/Peoples/Events2/
SeasonAway.cs` (the kind `r14:away` registered). Changed: `Defs/DilemmaDefs/Rimfolk_Dilemmas_Faith.xml` (the clash question's
shared wait) and `Defs/IncidentDefs/Rimfolk_Round12_EventsGaps.xml` (the rule on drink's), and the measured part of
`docs/review-events-council-2.md`.

## Not tried in the game

Nothing of the round has run in the game; the build, the def validator, the tests and the audits pass. Worth watching:

- The ritual spot and the small altar in the dining room: where in the room they land, and whether the game's rites then use them.
- The hour of recreation in the timetables: that the believers keep it, and that the prayers that evening gather at the spot.
- The guest's prayers at the place with the colonist beside them, and the guest sleeping by the gate after.
- A role given by the council: the role's clothes and the work it rules out, as the game applies them.
- The two quarrelling colonists sat down at a table, and a conversion some days later.
- The hangover's work handed over for the day and given back the next.
- The cask brought by a courier before the feast, and the tea or coffee bill at a Vanilla Brewing Expanded bench.
- A drug policy of one's own created and named, and the colony's other policies left as they were.
- Two growers walking out to the neighbours' town and home again with the grain; the hunter home with the land's meat.
- The seed carried out to the visitor and the courier coming back some ten days on with a third more and the letter.
- The woodcutters felling trees with their axes just outside the home ground, and the logs by the stumps.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

None of the twelve needs a mod the player hasn't enabled: Ideology's ritual spot and altars, Vanilla Brewing Expanded's teas and
coffees, the mead, wine and spirits of Rim-Bees, Vanilla Factions Expanded - Medieval 2, Alpha Crafts and Vanilla Brewing
Expanded, and Alpha Memes' and Vanilla Memes Expanded's roles all come in by themselves. Of the subscribed mods that are off:

- **Tavern** (https://steamcommunity.com/sharedfiles/filedetails/?id=3775694305; 1.6 and 1.7, kept up): tavern furniture and
  drink for the evenings. The drink events would read its drinks by what they are with nothing named; its rooms would be one
  more place the colony gathers.
