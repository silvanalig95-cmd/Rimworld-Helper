# Content round 13: the lands (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going until
i have no tokens". This round (prefix R13L) fills the gap the coverage tools showed in what the land itself brings: events with
lines for a land were one or none for most lands (the jungle none at all, and the player's own colony is in a jungle, with a river
about 40 cells out and tapirs and cassowaries among the game), the lives barely read the hot and the cold lands, the old had one
ambition, and the council's question lines for the caves, the lake, the oasis, the canyon, the island, the cliffs and the crater
were one or two each. Fifteen pieces inside the frames there are: eight events on the map (`HappeningWorker_Setting`, through
`HappeningWorker_R13L`), two wishes, two life goals, two ambitions and one council question. No new system, window, setting,
saved collection, `Sched` offset or mood; no decree and no happening of the gods.

## The gaps, before and after

Counted by `python3 Tools/event_coverage.py` and `python3 Tools/lives_coverage.py` before the round and after it.

| | Before | After |
|---|---|---|
| Events' lines for a land | desert 1, tundra 1, boreal 1, jungle 0, swamp 1, forest 3, mountains 2, hills 1, coast 1, river 2, lake 1, oasis 2, valley 2, canyon 2, island 2 | desert 3, tundra 3, boreal 4, jungle 6, swamp 6, forest 4, mountains 4, hills 3, coast 5, river 4, lake 2, oasis 5, valley 3, canyon 3, island 3 |
| Events whose worker reads the land in code | 115 | 123 |
| Events in winter (weather of them) | 21 (10) | 21 (10): none of the round's is a winter piece; the cold ones come by the cold itself, any season |
| A summer event that never comes where summer never ends | 1 | 0 (the white nights, a far-north piece, now named in the tool as rightly so) |
| Council's lines for a land | caves 1, lake 2, oasis 2, canyon 2, island 2, cliffs 2, crater 2, mountains 7, hills 7 | caves 2, lake 3, oasis 3, canyon 3, island 3, cliffs 3, crater 3, mountains 8, hills 8 |
| Wishes by land: jungle and forest, the cold lands, wet land | 0, 1, 1 | 2, 2, 2 |
| Life goals by land: desert, jungle and forest, the cold lands, wet land | 0, 0, 0, 1 | 1, 2, 1, 2 |
| Ambitions of the old | 1 | 3 |

**The lives' tool, fixed.** `Tools/lives_coverage.py` says it reads the land a worker names (`Lands.Of(map)` with "jungle",
"coast"...), but it read the code through the impact audit's reader, which blanks every string, so it never found one. It now reads
the worker's own text with its strings kept (`worker_words`). Of the pieces before this round only one more is counted by it: round
12's old hand at the rock face, for the hills. `docs/review-lives-2.md`'s measured part is rewritten with it.

**The white nights.** `event_coverage.py` counted the white nights (`Council_Evt_WhiteNights`) as a summer piece that never comes
where summer never ends. It comes only on a tile at 4 C or colder, far from the equator, where the game's endless summer never is,
so that is right; the tool now names it in `SUMMER_EXEMPT` and counts it apart.

## The rules on every item

- **Trade-offs the game keeps, no mood.** `python3 Tools/impact_audit.py --filter R13L`: events 24 answers, none flavour-only,
  thin, empty or promising more than they do; the council question's one empty answer is its plain refusal. No answer and no wish
  carries a mood: the two wishes' memories are rest, trust and practice instead (`RewardInstead`), so the mood balance is as the
  balance pass left it and `docs/balance-report.md` is not regenerated.
- **On the map, by the game's own work.** Bills first in line at the colony's benches (food that keeps, sleeved shirts, warm
  clothes), couriers of a people at peace (meat given, wood bought), growing zones with the wild growth marked for the game's
  cutting (a field, a woodlot, a field this side of the water, a grove), blueprints for the builders (a plank bridge, a cooler, a
  second door), a day's rest in bed, work handed over for three days by the game's own work settings and put back after
  (`AnswerShifts.HandOver`), trees marked for felling, ripe trees marked for picking, a bed marked to be moved indoors, a store
  marked out under the sky; work parties and a watch of the play-out frame. Every walk goes through the play-out frame.
- **Harm.** Nothing hurts anyone by the round's own doing. The bites' event speaks of the existing rule that untended insect bites,
  a day old in a land with the game's malaria, may carry it (`Harm/Untended.cs`, the shared budget's "small things"): it comes only
  where that rule can act (the biome lists malaria, the ailments and that harm are on) and while there is still time, and its
  answers are what that rule rewards (bites tended in bed, clothes over the arms halve it; a bed indoors halves it, the wish).
  Heatstroke, hypothermia and frostbite stay the game's.
- **Every age.** Every event and the council question have a tribal, a medieval, an industrial and a spacer opening and one for any
  colony; every wish, life goal and ambition has its request, chosen or pitch line in each age. The means are the colony's own: a
  passive cooler without power, the electric one set in the wall with it; any bench's clothes; the game's door and bridge.
- **The lands.** Every event has lines for four lands or more (the jungle in six of the eight); the council question for the caves,
  the canyon, the cliffs, the crater, the lake, the island, the oasis, the mountains and the hills.
- **Text.** Event cards, messages and the interface in plain words; the wishes, life goals, ambitions and the council question in
  the flavour style. No god named, nothing by kin, no countdown, no em dash or exclamation mark, no line where both speakers
  "propose" or "suggest".
- **Quiet Wonders' effects** where something shows, the game's own only when it showed nothing: flies over the turning meat and
  round the bitten one, seeds over the felled ground and the new fields, ripples at the ford, a splash where the bridge goes, heat
  haze in the hot workshop, breath in the cold, falling leaves at the ripe trees, build dust at the cooler and the door, snow puffs
  where the frost store is marked.
- **The full mod pool**, by what a thing is: food that keeps is any cooking recipe that keeps long and takes meat (round 12's choice:
  the game's pemmican, Alpha Bees', a mod's survival meal); the meat any meat; the woodlot any tree the colony can sow that gives
  wood, the land's own first (Vanilla Plants Expanded's, ReGrowth's); the main crop the colony's own; sleeved and warm clothes any
  bench's of any mod (Vanilla Apparel Expanded's), the warm ones by the game's own insulation in the warmest stuff in store; who
  stands the heat or the cold by the game's comfortable temperatures, which a xenotype's genes and their clothes set (Alpha
  Genes', the game's); wild fruit any tree whose harvest is food (Vanilla Plants Expanded's banana, mango, apple; the game's and
  Odyssey's cocoa); flowers any plant grown for its beauty (Vanilla Plants Expanded - Flowers'). The cooler is the game's own by
  name (the electric one in a wall, the passive one), the bridge and the door too. `python3 Tools/poolcheck.py` is OK, and
  `python3 Tools/plainlist_audit.py --check` prints "plain list: OK".

---

## Eight events on the map (R13L-E1 to R13L-E8)

`Defs/IncidentDefs/Rimfolk_Round13_Lands_Events.xml`; worker `HappeningWorker_R13L`, readings `R13LEvents` and the effects in
`Source/ColonyCouncil/Happenings/Round13LandsEvents.cs`; rules in `R13LMath` (`Happenings/Round13LandsMath.cs`). Each is drawn by
the storyteller like Rimfolk's other events (chance 0.6, the fruit 0.5), at most once in 30 days (the cleared ground, the ford and
the fruit 40), and only while its trigger holds. How often below is how often the trigger holds.

| | Lands | When | Answers, on the map | How often: the player's jungle; a temperate colony |
|---|---|---|---|---|
| E1 meat turning in the heat | jungle, desert, swamp, oasis, coast | 25 C or more outdoors, 30 or more fresh meat of one kind in the stores that turns within three days at the heat it lies in, a people at peace | the meat put up as food that keeps (two batches first at the stove for the best cook, round 12's bill); or given to their people (their courier comes for up to 75, goodwill +4); or let it be (it rots, the game's own) | whenever the hunt fills a store that isn't cold: the save holds about 730 meat (cassowary, alpaca, pig) and two wall-mounted coolers of a mod, so only for meat stored outside a cold room. Temperate: summer days of 25 C or more, without a freezer |
| E2 the cleared ground grows back | jungle, forest, boreal, swamp | spring to autumn (the endless summer too), a wood the colony felled within 45 cells of its middle growing back (the land's own regrowth, `Nature/LandRegrowth.cs`, at brush or young trees: 12 to 60 growing days after the felling), 12 or more cells of good soil in it | a field there for the main crop (a growing zone of up to 30 cells, the wild growth marked for cutting, a work party to cut and sow); or a woodlot (the same ground sown with a tree the colony can plant, the one that stood there first); or let the wood come back | the jungle grows every day, so from about two weeks after any felling near the colony until two months on. Temperate: the same window counted in growing days only |
| E3 bites that carry fever | jungle, swamp, river, coast | the biome lists the game's malaria, the ailments and their harm on, a grown colonist with insect bites (Rimfolk's ailment) untended and under a day old | they rest in bed for the rest of the day, where the colony's doctor tends patients (the game's own tending); or sleeved shirts ordered at the bench for those with bare arms (up to four, the cheapest that covers the arms); or let them scratch (the existing rule may give malaria) | the jungle's insects bite whoever spends hours outdoors, several times a season. Temperate forest: never (no malaria) |
| E4 wading to the fields | river, jungle, swamp, valley, lake | rain on three of the last seven days, the straight way from the colony's middle to its biggest field (else the fishing ground) wades 2 to 20 cells of shallow water and no deep water | a plank bridge marked over the ford (the game's own, its wood shown; a work party of two builds it); or a field this side of the water (up to 20 cells near the middle with no water between, a work party sows it); or wade as before | only where a field lies across water: the player's river is about 40 cells out, so when a field is laid beyond it |
| E5 the workshop in the heat | desert, jungle, oasis, canyon | 11 to 17 o'clock, a room with a bench at 32 C or more and nothing cooling it, its worker, and someone who can do the work whose comfort reaches 5 C higher (clothes, genes) | a cooler marked (the electric one set in the outer wall with power, its cold side in the room; else a passive one inside); or the other takes the bench's work for three days (put back after); or carry on | hot afternoons in a workshop without a cooler; the save has a passive cooler and two wall-mounted coolers of a mod, so not where those stand. Temperate: heat waves |
| E6 little wood on the cold land | tundra, boreal, mountains, hills, coast | 0 C or colder, a fire of the colony's that burns wood, under 150 logs, fewer than 8 grown trees within 40 cells but some on the land, a people at peace | 150 logs bought from them (paid at their worth and 15% more, their courier brings them and takes the silver); or the 12 nearest trees marked for felling, far as they are, and a felling party; or make the wood last | never in the jungle. Temperate forest: hardly ever (trees everywhere). Tundra, ice and a cleared boreal valley: most winters |
| E7 out in the deep cold | tundra, boreal, mountains, hills | 8 to 17 o'clock, -15 C or colder, someone who hunts, fells, mines or hauls whose comfort ends 10 C or more above it, and someone who stands the cold 5 C better | warm clothes ordered (the warmest the benches make, in the warmest stuff in store, up to three); or the other takes the outdoor work for three days; or carry on | never in the jungle. Temperate: deep cold snaps only. Tundra and boreal winters: often, until everyone is dressed for it |
| E8 fruit on the wild trees | jungle, oasis, coast, island, swamp | two or more wild trees of one kind whose harvest is food ripe within 60 cells | the ripe ones marked for picking (up to 30) and a picking party; or a grove of the colony's own beside the fields (up to 9 cells, sown with that tree, only where the colony can sow it); or leave it | the save has wild banana, apple and peach trees (Vanilla Plants Expanded's) and a cocoa tree, but all 90 cells or more from the colony, so not yet: when two of one kind stand ripe within 60 cells. Temperate: the same, with its own fruit trees |

## The council's question (R13L-C1)

`Defs/DilemmaDefs/Rimfolk_Round13_Lands_Council.xml`, `Source/ColonyCouncil/Dilemmas/DilemmaWorkers_Round13Lands.cs`.

| | Lands | When | Answers, on the map | How often |
|---|---|---|---|---|
| C1 one way out | caves, canyon, cliffs, crater, lake, island, oasis, mountains, hills | the colony's rooms have one door to the open between them (round 12's reading of an outer door), three rooms or more, three grown people or more, and a wall of the colony's between a room and the open, 12 cells or more from that door, where a door can go | a second door marked over the far wall (the game's door, of the wall's stuff where a door takes it) for the builders; or a lantern by the door at dusk and a watch kept there through the night; or one door will do | a colony's first seasons, while it has one way in; the player's colony has 43 doors and is past it |

## The lives (R13L-W1, W2, G1, G2, A1, A2)

`Defs/WishDefs/Rimfolk_Round13_Lands_Wishes.xml`, `Defs/AspirationDefs/Rimfolk_Round13_Lands_Aspirations.xml`,
`Defs/AmbitionDefs/Rimfolk_Round13_Lands_Ambitions.xml`, `Defs/ThoughtDefs/Rimfolk_Round13_Lands_Thoughts.xml`; workers and goals in
`Source/ColonyCouncil/Arcs/Round13Lives.cs`. The wishes take a share of the wish roll (about one every nine to twelve days a
colonist), the life goals and ambitions their frames' own draws.

**W1. A bed under a roof** (`Rimfolk_R13L_Wish_DryBed`; the jungle, the swamp): someone whose bed stands out in the open on land
where the game's malaria comes (the jungle or the swamp by Rimfolk's lands), and a room indoors with space for it. Promised (or done
by themselves), the bed is marked to be moved indoors by the game's own reinstalling (a bedroom or barracks first). Met once it
stands indoors: a bed indoors halves the chance that their bites carry malaria (the existing rule). Rest and a little trust instead
of mood. In the player's jungle: while anyone sleeps in the open; never on land without malaria.

**W2. A store out in the frost** (`Rimfolk_R13L_Wish_FrostStore`; the tundra, the boreal forest): a cook (or someone with Cooking 5)
on a cold land at -4 C or colder, with raw food in the stores that is not frozen and no store of the colony's that freezes (and no
freezer). Promised (or done by themselves), a store of six cells out under the sky near the kitchen takes the colony's raw meat and
raw food first (the game's stockpile; the player clears it in the thaw, as its description says). Met once a store for meat lies
below freezing. Practice at cooking instead of mood. Never in the jungle; every cold snap on the tundra and in a boreal winter until
there is one.

**G1. Sow this land the year round** (`Rimfolk_R13L_Asp_SowAllYear`; the jungle, the desert, the swamp): on hot land with no winter
(one of those lands on a tile of 18 C or more), a grower sets their heart on 300 seeds sown (the game's record), since nothing stops
the sowing there. Reached, it marks growing (the goal's own skill: it never slips). Any of the player's five who grow.

**G2. Feed the colony from the hunt** (`Rimfolk_R13L_Asp_ColdHunt`; the tundra, the boreal forest): on a cold land, someone who can
hunt sets their heart on twelve animals brought down (the game's record), since little grows there. Reached, it marks shooting.
Not where their faith forbids hunting.

**A1. A garden for the elders** (`Rimfolk_R13L_Amb_ElderGarden`): twelve flowers the colony sowed growing in its home ground at once
(the game's roses and daylilies, any mod's flower), proposed while an elder is at home. Reached, the elders are given a supper among
the flowers (the feast engine). The player's colony has three elders (Yun 53, McCoy 50, Gill 59) and no flowers sown yet.

**A2. The elders' craft taught on** (`Rimfolk_R13L_Amb_EldersCraft`): each elder at home whose best craft is 10 or more has someone
younger at home at 6 or more in it, proposed while one of them has nobody. Reached, a cup is raised to the elders. In the player's
save: Yun's mining (11; the younger best at 4) and Gill's art (10; the younger best at 1) are not taught on yet; McCoy's fighting
up close is (Cait has 13).

## Measured

- `python3 Tools/event_coverage.py --check` and `python3 Tools/lives_coverage.py --check` pass; the counts above. Near-duplicates
  14 as before (none of the round's), nothing never true, no age without an opening.
- `python3 Tools/impact_audit.py --filter R13L`: no answer flavour-only, thin, empty or promising more than it does but the council
  question's plain refusal.
- `python3 Tools/playout_audit.py`: the round's effects in its list; the two "carry on" refusals read and skipped
  (`Tools/playout_skips.txt`).
- `python3 Tools/interaction_audit.py --open`: nothing open (the work handed over is the council's word, told as news).
- The triggers in the player's jungle are from their save (`Eastern Menistan.rws`, read as text with Python, day 24): the meat in
  store, the wild fruit trees, the coolers, the beds, the elders and their skills.

## Files

New: `Defs/IncidentDefs/Rimfolk_Round13_Lands_Events.xml`, `Defs/DilemmaDefs/Rimfolk_Round13_Lands_Council.xml`,
`Defs/WishDefs/Rimfolk_Round13_Lands_Wishes.xml`, `Defs/AspirationDefs/Rimfolk_Round13_Lands_Aspirations.xml`,
`Defs/AmbitionDefs/Rimfolk_Round13_Lands_Ambitions.xml`, `Defs/ThoughtDefs/Rimfolk_Round13_Lands_Thoughts.xml`,
`Languages/English/Keyed/Rimfolk_Round13_Lands.xml` (`CC_R13L_*`), `Source/ColonyCouncil/Happenings/Round13LandsEvents.cs`,
`Source/ColonyCouncil/Happenings/Round13LandsMath.cs`, `Source/ColonyCouncil/Dilemmas/DilemmaWorkers_Round13Lands.cs`,
`Source/ColonyCouncil/Arcs/Round13Lives.cs`, `Tools/Tests/Round13LandsTests.cs`, this page.

Shared, appended: `Tools/Tests/Tests.csproj` (the maths linked), `Tools/Tests/Program.cs` (the test registered),
`Tools/playout_audit.py` (the round's effects), `Tools/playout_skips.txt` (two refusals). Changed: `Tools/event_coverage.py` (the
white nights named as rightly no endless-summer piece), `Tools/lives_coverage.py` (the land a worker names read with its strings
kept), and their measured parts in `docs/review-events-council-2.md` and `docs/review-lives-2.md`.

## Not tried in the game

Nothing of the round has run in the game; the build, the def validator, the tests and the audits pass. Worth watching:

- The meat's bill (which food that keeps the player's mods give: pemmican, Alpha Bees' preserved meat) and the courier taking the
  meat while it is still fresh.
- The felled ground: which patch is read, the growing zone over it, the growers cutting the young growth before they sow, and which
  tree the woodlot takes on a jungle map (the colony's sowable trees there).
- A bitten colonist sent to bed and the doctor coming to tend the bites; the sleeved shirts' bill (which apparel is cheapest with
  sleeves in the player's list).
- The ford's bridge cells on a river map, and the near field's place.
- The electric cooler set in a wall with its cold side in the workshop (the game's placement over a wall), and the passive one inside.
- Work handed over for three days and put back (the hunting, the bench's work).
- The bought wood set down by the gate and the silver taken.
- The bed reinstalled indoors and reclaimed by its owner; the frost store out under the sky.
- The second door placed over the far wall.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

None of the fifteen needs a mod the player hasn't enabled: Vanilla Plants Expanded's fruit trees and flowers, Vanilla Apparel
Expanded's clothes, Alpha Bees' and Vanilla Cooking Expanded's food that keeps, Alpha Genes' heat- and cold-tolerant genes and
ReGrowth's trees are all on and come in by themselves. For the cold land's hunt, **Medieval Total Rim: Animals**
(https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; 1.6 and 1.7, needs Medieval Total Rim: Core), named by rounds 11
and 12, would add game to the boreal forests.
