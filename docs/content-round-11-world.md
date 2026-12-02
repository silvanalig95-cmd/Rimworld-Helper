# Content round 11, the world: camps, world events, missions and encounters (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going until
i have no tokens"; earlier, more content in the existing categories, "except maybe decrees, since too many makes it confusing".
This is the round's world part (prefix `R11W`): six world events, five camps, four missions (requests from neighbours) and four
encounters, built beside the round's council questions and events and a review of the calendar and the faith. Everything sits
in a frame that exists: world events (`WorldSituationDef` with a `SituationWorker_Variety`), camps (`CampKindDef` with a
`CampWorker`), the missions' data frames (`MissionHands`, `MissionKeep`, `MissionDelivery`) and encounters (`EncounterDef`). No
new system, window, setting, saved collection or `Sched` offset, no decree and no happening of the gods.

What makes this round different: **trade-offs, not moods**. No answer of the round gives a mood; each changes goods, silver,
a beast, a skill, goodwill, the region's fortunes or prices, or sends someone away for days. **Triggers that really come**:
each was measured on the player's own world (below), and every one but two holds on the player's own map.

## What there was, counted, and the gaps chosen

Counted from the defs before this round.

| Frame | Before | Thin | Filled here |
|---|---|---|---|
| World events | 121; by season any 93, spring only 1, summer only 0, spring and summer 2, summer and fall 0 (but in four-season sets); lands tied in code: jungle 1, desert 1, coast 1, hills/mountains 1, marsh 1, a frozen river or lake 1, open grassland 0, a river in summer 0, hot wet land 0; good years that cheapen goods at a people's towns: food, cloth, steel (none for medicine or wood) | grassland, hot wet land, rivers out of winter, summer as such; the region's good years for medicine and wood | 127: the grass fire (grassland, summer), the fever season (hot wet land), the low water (a town on a river, lake or coast, summer and fall), the herb year and the great clearing (medicine and wood cheap), the lambing (spring) |
| Camps | 109; by season any 87, summer only 0 (summer and permanent summer 1), spring only 1; lands tied in code: hills/mountains 1, jungle 1 (and the fall woods), desert 1, coast 1, marsh 1, grassland 0, a river or lake 0 (the fishers need any water with fish), the cooler lands only in winter; in their people's spacer form 32 (tribal 44) | grassland, rivers and lakes, warm woods, the cooler lands in summer; summer as such; the spacer forms | 114: hay-mowers (grassland, summer only), boatmen (river, lake or coast), honey-hunters (warm woods), berry-pickers (the cooler lands, summer and fall), charcoal-burners (woods, the cool months); each with its spacer form |
| Missions | 81 neighbours' requests; by season any 77, winter 2, fall 2, spring 0, summer 0; hands asked by skill: no general one for miners; delivery of drink 0; stores kept 1 | spring and summer; miners; drink; stores kept | 85: diggers for a silted well (spring, miners), hands for the haymaking (summer, growers), their wool kept (spring and summer, a store kept), drink for their harvest-home (summer and fall) |
| Encounters | 299; lands: any 254, grassland 1, forest 1, jungle 3, hills 4, mountains 4; hot weather 1; skills taught: cooking 1, shooting 1, mining 1 | grassland, the hills and rock, the woods in the rain, hot days; cooking, shooting, mining | 303: meat kept in the heat (a hot day, Cooking), tracks in the grass (grassland, Shooting), stone that rings true (hills, mountains, caves, canyons, cliffs, Mining), dry tinder in the wet (the woods and jungle in the rain, Plants) |

## How often each comes: measured on the player's own world

The player's newest save (Eastern Menistan, read with Python from its own files, nothing run from it) was decoded tile by tile:
every land tile's biome, average warmth, yearly rain, hilliness and mutators (rivers, coasts, lakes), read the way Rimfolk
reads a map's land (`Strangers/Lands.cs`). 130,536 settleable land tiles (no ocean, sea ice, lake or impassable mountain).
Each rule below is the round's own (`R11WMath`); where the code reads the map itself (wild grass, berry bushes, trees), the
share is of the land the rule's biome and climate part allows, and the map's own count narrows it further.

| Piece | Its trigger | Share of the world's land | When in the year | The player's map (tropical rainforest, 27 °C, 2569 mm, a river) |
|---|---|---|---|---|
| W1 the herb year | average 2 °C or warmer, 500 mm of rain or more | 79% | spring and summer | yes |
| W2 the lambing | average -6 °C or warmer, and a fold's beast that can live there now | 93% | spring | yes |
| W3 the grass fire | grassland, or open land 8 °C or warmer with 250 to 1200 mm | 27% | summer | no (jungle) |
| W4 the fever season | jungle, or 20 °C or warmer with 1200 mm or more | 31% | summer and fall | yes |
| W5 the low water | a friendly town within 15 tiles on a river, a lake or the coast | of the save's 167 towns not at war with the colony, 31 sit on water (19%); with twenty or so in reach, one of them nearly always | summer and fall | yes |
| W6 the great clearing | wooded land, or 60 grown wild trees on the map | 81% (woods, or rain 600 mm and above freezing for trees) | fall and winter | yes |
| K1 hay-mowers | grassland, or open land 4 °C or warmer with 250 to 1400 mm, and 120 wild grass plants | 33% | summer | no (wooded) |
| K2 boatmen | a river, a lake or the coast, water on the map, above freezing | 12% (rivers 7%, coasts 5%) | spring to fall | yes |
| K3 honey-hunters | honey in the game (the player's Medieval 2 and Alpha Bees), 10 °C or warmer, woods or 30 grown wild trees | 60% | spring to fall | yes |
| K4 berry-pickers | average 16 °C or cooler, 8 wild berry bushes | 35% (cool land with rain 400 mm or more) | summer and fall | no (hot) |
| K5 charcoal-burners | woods or 40 grown wild trees, average -8 °C or warmer | 79% | fall to spring | yes |
| X1 meat kept in the heat | a hot day for the colonist | 50% of the land averages 18 °C or more | any season | yes |
| X2 tracks in the grass | grassland, by day outside | 12% | spring and summer | no |
| X3 stone that rings true | hills, mountains, caves, canyons or cliffs | 23% | any | no (flat) |
| X4 dry tinder in the wet | jungle, forest, the northern forest or marsh, in the rain | 27% | any rainy day | yes |
| M1 diggers for the silted well | two miners (Mining 4) and a third grown hand at home, a friendly town within three days | any land | spring | yes |
| M2 hands for the haymaking | two growers (Plants 3) and a third at home, a friendly town within three days | any land | summer | yes |
| M3 their wool kept | a stockpile | any land | spring and summer | yes |
| M4 drink for their harvest-home | the colony brews (Brewing, a fermenter) or keeps ten drinks | any land | summer and fall | yes, once brewing |

A world event then takes its share of the world events' draw (one every 30 to 60 days by default, the six at 0.5 each among
about 105 of weight in all, fewer of them fitting at any one time, never two of a kind at once); a camp its share of the camps that fit (the round's at 0.35 to 0.4, the
older at 0.35 to 1); an encounter is one of the many on a ten- or twelve-day rest for each; a mission takes a share of the
missions' one draw (`NeighboursFourMath.PoolFactor`, at 0.3, the share of the round 8 and 9 missions). None waits on a state
of the land that comes once in years (the review of rounds 8 to 10 found four that did).

## The rules on every item

- **On the map or in the world, with a real effect.** Every answer but the plain refusal changes something the game keeps:
  goods carried out and paid for, goods bought and carried in, young beasts that are the colony's, a colonist away for days
  and home with a skill and goods, goodwill, a lesson at a visitor's side, the region's fortunes and prices.
  `python3 Tools/world_impact_audit.py`: none of the round's answers flavour-only but the refusals; `Tools/playout_audit.py`:
  no candidates (four told-after lines and a refusal in its skip list).
- **Trade-offs.** Each choice has two reasonable answers besides the refusal, or one with a cost: silver for goods, goods for
  silver at half again their worth, goods given for goodwill, days of a colonist away for a skill and goods, a few hours of one
  at the gate for less, the camp's tension for a share of what it takes from the colony's land.
- **Never one held.** Who goes is the frames' own: a world event's beat names the colony's best at its skill, and the far errand
  (`WorldEffect_Away`) is greyed while they are down, drafted, in a break, away, or one of the last two grown hands; a camp's ask
  takes the best at its skill among those free; a mission's hands are the caravan the player forms. An answer that sends
  someone for their skill trains it.
- **Harm through the shared budget.** None of the round hurts anyone by its own doing. The doctor sent to the fever's sickhouse
  goes to a town with sickness in it, and the far errand's own risk applies (`Harm/SickHome.cs`: the card names it, the budget
  rolls it).
- **The region.** Each world event moves its people's fortunes (`prosperity`, -4 to +3); the grass fire's, the fever's and the
  low water's endings move them again by how it went (`WorldEffect_Fortune`). Prices at their towns follow
  (`RegionPricesMath`): medicine cheap in the herb year, wood cheap in the clearing, food dear after the grass fire, medicine
  dear in the fever. This builds on content round 10's three fortunes without repeating their goods.
- **Every age.** Every world event's start in the four ages of its people (`[theirTribal]` to `[theirSpacer]`), every camp's
  title and letter in the four (`[their:tribal]` to `[their:spacer]`), every mission's opening in the asking people's age and
  the Empire's own titles and honour, every encounter's visitor of a low-tech or a high-tech people. Goods follow the age:
  herbal medicine or industrial, pemmican, wine, chemfuel or components.
- **The full mod pool, softly.** Medieval 2's raw honey and RimBees' honey (`MayRequire`), Medieval 2's wine before the game's
  beer, Odyssey's, ReGrowth's and Vanilla Plants Expanded's wild berry bushes for the pickers, Vanilla Animals Expanded's camel
  and Odyssey's muskox among the fold's beasts with the game's sheep, goats, alpacas, yaks and cows. `python3 Tools/poolcheck.py`
  is OK.
- **Quiet Wonders.** The mowers' scythe shows earth and a leaf where it cuts (`QWSweep.Uprooted`), the boatmen's mending a
  splash (`R8CCamps.Splash`), the honey-hunters' smoke going up the trunk (`QWSweep.Smoke`), the charcoal clamp's smoke and
  embers (`QWSweep.Burn`), the young beasts let down at the gate a little dust (`QWSweep.Kick`); each with the game's own effect
  as the fallback. A berry bush shaken as it is picked shows Quiet Wonders' leaves only (nothing showed there before).
- **Words.** Camps and world events in their flavour style; missions, encounters, messages and the Almanac plain. Lines said
  aloud are one sentence. No countdown, no em dash, no exclamation mark, no god named or meant; nothing read by kin.

---

## World events (R11W-W1 to R11W-W6)

`Defs/WorldSituationDefs/Rimfolk_Round11_World.xml`, workers in `Source/ColonyCouncil/World/Variety/WorldRound11.cs`
(`SituationWorker_R11W*`, the young beasts' `WorldEffect_R11WYoung`), rules in `Round11WorldMath.cs` (`R11WMath`).

- **R11W-W1. The herb year** (`herbyear`; spring and summer; fortune +3; medicine cheap at their towns): their herb-sellers sell
  medicine of their age at six tenths of its worth at the gate; later their herb-keeper asks the colony's best grower (Plants 3)
  to their gardens for two days (Plants 800, Medicine 300, a bundle of herbal medicine home, goodwill), or stays the afternoon to
  show them the herbs at the gate (a lesson, Medicine), or nothing.
- **R11W-W2. The lambing** (`lambing`; spring; fortune +2): their herders bring a pair of young beasts of a fold's kind that can
  live on the colony's land now (sheep, goat, alpaca, yak, cow, muskox, camel), for silver at under half a grown one's worth
  each, or for raw food to the same worth; later a shepherd asks for the colony's best with animals (Animals 4) at the lambing
  for two days (Animals 900, one young beast home with them, goodwill).
- **R11W-W3. The grass fire** (`fire`, with the great fire; summer; fortune -4; food dear): their herder asks to buy sixty hay at
  half again its worth, or for it as a gift (goodwill 7); later their town asks the colony's best grower (Plants 3) to help cut a
  firebreak for two days (Plants 700, goodwill 5), or ten meals for the crews (goodwill 4). Ending: the fields saved (fortune
  +2, with the colony's help) or burned (fortune -3).
- **R11W-W4. The fever season** (`sickness`, with the plague; summer and fall; fortune -4; medicine dear): their runner asks to
  buy six doses of medicine at half again their worth, or for them as a gift (goodwill 8); later their healer asks for the
  colony's doctor (Medicine 5) for three days at the sickhouse (Medicine 1200, goodwill 8, the sick town's risk), or thirty cloth
  for its beds (goodwill 4). Ending: passed (fortune +2, with the colony's help) or a hard season (fortune -2).
- **R11W-W5. The low water** (`lowwater`; summer and fall; fortune -2): a friendly town in reach on a river, a lake or the coast
  ([river], [lake], [coast]: its water too low for the boats, or its harbour silted). Boatmen stranded on the colony's side sell
  their cargo at six tenths of its worth at the gate (pemmican, wine or beer, chemfuel, components by their age), or take a meal
  and a night by the wall (goodwill 3); later their boatmaster asks the colony's best builder (Construction 4) to dig the channel
  at the town for two days for a wage (Construction 700), or buys thirty logs for rollers (50 silver). Ending: the boats move
  again (the first traders come by the gate) or wait for the water.
- **R11W-W6. The great clearing** (`clearing`; fall and winter; fortune +3; wood cheap): their carters sell a stack of logs at six
  tenths of its worth at the gate; later their reeve asks the colony's best woodcutter (Plants 4) to the felling for two days
  (Plants 800, a cart of logs following them home, goodwill).

## Camps (R11W-K1 to R11W-K5)

`Defs/CampDefs/Rimfolk_Round11_Camps_World.xml`, workers in `Source/ColonyCouncil/Camps/CampRound11World.cs`
(`CampWorker_R11W*`, and two small effects: `DilemmaEffect_R11WCampPays`, what a camp pays for goods carried to its fire, and
`DilemmaEffect_R11WCargo`, the boatmen's cargo by their age; `DilemmaEffect_R11WHoneyShare`, the honey-hunters' share).

- **R11W-K1. Hay-mowers** (summer only; grassland or open land good for hay, 120 wild grass plants): by day they mow the wild
  grass round their camp, three plants an hour where each stands. Asks: a load of their hay (sixty, carried to the gate, for
  silver); a share of it for the grass (thirty hay set out at their camp, and their tension up); a lesson with the scythe (Plants).
- **R11W-K2. Boatmen** (spring to fall; a river, a lake or the coast): by day one mends the boat at the water's edge. Asks: some of
  their cargo (forty, by their people's age, for silver); forty of the colony's logs carried to their fire for the mending,
  paid at a fifth over their worth; a lesson at the hull (Construction).
- **R11W-K3. Honey-hunters** (spring to fall; warm woods; only with the mods' honey): by day one smokes the bees out of a grown
  wild tree near their camp. Asks: a crock of honey (fifteen, for silver); a share for the colony's trees (ten honey at their
  camp, their tension up); a lesson at the hives (Plants).
- **R11W-K4. Berry-pickers** (summer and fall; the cooler lands, eight wild berry bushes): a family who pick the land's wild
  berries with the game's own harvest (their kind's gathering, the bushes of the game and the mods first). Asks: a basket
  (forty berries, for silver); a share for the colony's bushes (twenty berries at their camp, their tension up); a lesson among
  the bushes (Plants).
- **R11W-K5. Charcoal-burners** (fall to spring; woods): they burn a clamp by their fire and fell a tree a day of the land's wood
  for it (the frame's own felling). Asks: sixty of the colony's logs carried to their fire, paid at a fifth over their worth (so
  they fell less); their fee for the wood (forty silver at their camp, their tension up); a lesson at the clamp (Crafting).

## Missions (R11W-M1 to R11W-M4)

`Defs/MissionDefs/Rimfolk_Round11_Away_Missions.xml`, on the frames' own workers; no code of their own.

- **R11W-M1. Diggers for the silted well** (`MissionHands`, kind `wellsilt`; spring): two miners (Mining 4) by caravan to a
  friendly town for a day; pay, a gift, Mining 800 each, the town's memory of who came; half the stay earns half.
- **R11W-M2. Hands for the haymaking** (`MissionHands`, kind `haymaking`; summer): two growers (Plants 3) for a day and a half;
  the same terms.
- **R11W-M3. Their wool kept over the summer** (`MissionKeep`, kind `woolkept`; spring and summer): a low-tech people's wool, a
  high-tech people's cloth (100 to 180) brought to the gate by their carts and kept in the stockpiles; a quarter of its worth for
  the keeping; what was used made good in silver at its plain worth.
- **R11W-M4. Drink for their harvest-home** (`MissionDelivery`, kind `harvestdrink`; summer and fall): 20 to 35 drinks (beer,
  wine, a mod's) by a set day, half again their worth; asked only of a colony that brews or keeps them.

## Encounters (R11W-X1 to R11W-X4)

`Defs/EncounterDefs/Rimfolk_Round11_Away_Encounters.xml`. A visitor and one of the colony's grown people, out on the land. No
mood: what they learn is the point.

- **R11W-X1. Meat kept in the heat** (a hot day): how their people keep meat in the heat (Cooking 250).
- **R11W-X2. Tracks in the grass** (grassland, spring and summer, by day outside): how to read the game's trails and stalk it;
  the colonist walks out along the trails to look (a walk); Shooting 200, Animals 100.
- **R11W-X3. Stone that rings true** (hills, mountains, caves, canyons, cliffs, by day): how their people tell sound rock by its
  ring and split it (Mining 250, Construction 100).
- **R11W-X4. Dry tinder in the wet** (jungle, forest, the northern forest, marsh, in the rain): how to find dry wood inside a
  dead branch and which bark catches (Plants 200).

## Fixed on the way

- **A far errand's goods were lost on the road home** (`World/FarErrands.cs`, `WorldEffect_Away.Apply`). What a colonist's
  days at a far town come to is applied when they are home, with the world event's own context; the goods the beat named
  ({THING}, set on the beat's copy of it by its worker) were not on that context, so a share brought home came to nothing
  while the letter said it was on their back: the year of game's meat (content round 9), the pressing's drink, the frost fair's
  goods, and the cook's share of the whale (content round 8). The beat's goods are now kept on the event as the colonist sets
  out (saved with it), so the homecoming brings them; the round's herb gardens, lambing and felling use the same.

## Files

- New: `Defs/WorldSituationDefs/Rimfolk_Round11_World.xml`, `Defs/CampDefs/Rimfolk_Round11_Camps_World.xml`,
  `Defs/MissionDefs/Rimfolk_Round11_Away_Missions.xml`, `Defs/EncounterDefs/Rimfolk_Round11_Away_Encounters.xml`,
  `Languages/English/Keyed/Rimfolk_Round11_World.xml` (`CC_R11W_*`), `Source/ColonyCouncil/World/Variety/WorldRound11.cs`,
  `Source/ColonyCouncil/World/Variety/Round11WorldMath.cs` (linked in the tests), `Source/ColonyCouncil/Camps/CampRound11World.cs`,
  `Tools/Tests/Round11WorldTests.cs`, this page.
- Shared, a few lines each: `Source/ColonyCouncil/World/FarErrands.cs` (the fix above),
  `Source/ColonyCouncil/World/Region/RegionPricesMath.cs` (the four events' goods),
  `Source/ColonyCouncil/Text/Facts/FactsMath.cs` (the five camps' facts tags), `Defs/AlmanacArticleDefs/Almanac_Camps.xml` and
  `Almanac_WorldSituations.xml` (a section each; no keyword changed), `Tools/world_impact_audit.py` and `Tools/playout_audit.py`
  (the round's four effects), `Tools/playout_skips.txt` (four told-after lines and a refusal), `Tools/Tests/FarErrandTests.cs`
  (the six answers that send a colonist away), `Tools/Tests/CampWordsSaidTests.cs` (the five workers' moments),
  `Tools/Tests/NeighboursFourTests.cs` (the four missions in the missions' one draw), `Tools/Tests/RegionYearsTests.cs` (the
  four events' prices), `Tools/Tests/Program.cs` (one line), `Tools/Tests/Tests.csproj` (one link). No `Sched` offset, no saved
  collection, no Almanac keyword changed.

## Not tried in the game

None of it has run in the game; the build, the def validator, the tests and the audits pass. Worth watching in play:

- The low water's town: one of a friendly people's towns on a river, a lake or the coast within fifteen tiles, and its words
  ([river], [lake], [coast]) matching that town's own water.
- The young beasts: young of the fold's kind, handed over beside the herder at the gate (and beside the colonist home from the
  lambing), the colony's own, with the dust where they are let down.
- The mowers cutting the wild grass where they stand (a few plants an hour), never in a zone or the colony's ground.
- The boatmen's mending at the water's edge, and their camp pitched where the water is near.
- The honey-hunters' smoke at the trunk of a wild tree, and the honey (Medieval 2's raw honey, or Alpha Bees' honey).
- The berry-pickers picking the wild bushes (the game's own gathering) and the leaves shaken from the bush as they pick.
- The charcoal clamp's smoke and embers by the fire, and their felling of a tree a day.
- The logs carried to the burners' and the boatmen's fire, and the silver set out at the camp's edge.
- The doctor's far errand to the fever town naming the risk of bringing the sickness home.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

Nothing here needs a mod the player hasn't enabled; the round draws on what is on (Medieval 2, Alpha Bees, Odyssey, ReGrowth,
Vanilla Plants Expanded, Vanilla Animals Expanded, Quiet Wonders). Of the subscribed mods that are off, **Medieval Total Rim:
Animals** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; catalogued for 1.6 and 1.7, kept up) has sheep,
goats and cattle breeds of its own that the lambing could bring, picked by name and softly, if the player enables it (it needs
Medieval Total Rim: Core).
