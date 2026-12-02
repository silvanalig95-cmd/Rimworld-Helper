# Content round 9, the land and the world (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", and earlier: more content in the
existing categories, "except maybe decrees, since too many makes it confusing". This part is the land and the world (prefix
R9W), built beside the round's other half (the people) and three reviews. Everything is inside the frames that exist:
events on the map told from data (`HappeningWorker_Setting`), council questions (`DilemmaDef` with a worker each), the gods'
own happenings (`OwnHappening` on the land and between two people), world events (`WorldSituationDef` with a
`SituationWorker_Variety`) and camps (`CampKindDef` with a `CampWorker`). No new system, window, setting, saved collection or
`Sched` offset, and no decree.

## What there was, and the gaps chosen

Counted from the defs before this round.

| Frame | Before | Thin, and filled here |
|---|---|---|
| Events on the map (with answers) | 469 (Nature 88); by season any 406, spring 35, summer 30, fall 28, winter 15 (and 11 of a winter that never ends); lines for a land: hills 0, coast 1, jungle 1, dry 1, hot 1, boreal 0, tundra 3; by hour (setting or lines): evening 0, dawn 1, night 5; the weather: fog 1, wind 0, snow 1; the living land read by four (the climate's snowless winter and warm spring, the still water drawn back, a boom of game) | 477 (Nature 96): the hills (fog), the coast (a wreck), the tundra and the northern forest (forms in four), fall 32, winter 17; evening 3, dawn 2, night 1 by their hours; fog, wind and drifted snow; five more read the living land: its newcomers, its birds' migration, the climate's cold fall, the wild's lean year, the land's wild grazers |
| Council questions | 352; any time 309, winter 13; land forms: coast 1, mountains 1, tundra 1, boreal 1, river 0, forest 0 | 360; coast 3, mountains 3, tundra 2, boreal 4, river 1, forest 1; one reads the living land's felled ground |
| The gods' happenings | 118 (70 on the land, 48 between); fewest on the land: Tamiu (key Mog) 3, Undertow 3, Ennu 4, Helios 4, Murmur 4, Ducat 4 (the others at the five the older rounds keep each god to); between: Hollin, Smoulder, Bellwether, Morel, Cirrus, Hush, Selene, Murmur 2 each | 124 (73 on the land, 51 between): Helios, Murmur and Tamiu on the land (each to four or five); Cirrus, Bellwether and Smoulder between two people |
| World events | 113 kinds 79; lands: coast 1, desert 1, jungle 1, cold 3, hills/mountains 0, marsh 0, a frozen river or lake 1 (the ice road); fall-only 0; following the living land: the drought and the hard winter | 118 kinds 84: the hills and mountains (the pass closing), the marsh (the bog road), a frozen river or lake (the frost fair), the fall (the pressing), and a year of game after the land's own boom |
| Camps | 105; lands: jungle 1, desert 1, coast 1, hills/mountains 0, marsh 0; fall-only 0; reading the living land 2 (the climate) | 109: the hills (shepherds), the marsh (eel-trappers), the fall woods (swineherds), the living land's newcomers (naturalists) |

## The rules on every item

- **The frames there are**, and their own effects; the few new ones are thin pieces over the game's own ways (plants marked
  for picking or cutting, grazers sent off the land, the colony's people walked home, rock marked for the miners, young trees
  planted one each by those who go, scrub marked, a fence marked, goods carried to the gate by their people).
- **A real effect on every answer but the plain refusal**, matching its words. `python3 Tools/impact_audit.py --filter R9W`:
  events 24 answers, none flavour-only, thin or empty; council 24 answers, the seven flavour-only and the one empty are the
  plain refusals. `dilemma_balance`'s measure: the only answers marked dominated are the plain refusals; none easy.
  `Tools/gods_impact_audit.py`: the six each with a game effect of their own; the unseen rule's counts unchanged (4 and 7).
  `Tools/world_impact_audit.py`: no flavour-only answer but the refusals; the four camps each with ways of their own.
  `Tools/playout_audit.py`: no candidates (the round's effects are in its list, a few told-after lines in the skip list).
- **Answers play out on the map**: who goes is the play-outs' own, or, for the gods and the round's own effects, never anyone
  drafted, in a break, down or on the player's order (`OwnHappenings.Held`, `OwnHappenings.GoTo`, `OwnBetween.Send`). An
  answer that sends someone for their skill trains it.
- **Quiet Wonders' effects** wherever something shows on the map, the game's own when it returns nothing: seed fluff over a
  newcomer plant, birds over the flock, mist on the hillside, the surf and its sound at the wreck, snow puffs at a drifted
  door, run dust where grazers bolt; the gods' through `Gods/QWGodFx.cs` (the sun's own look at the young trees, water signs
  and a marsh bubble at the spring, frost sparkles and the great cat's gold at the doorstep, the storm's drips over the fire,
  sparks at the forge, each god's own small look at the newborn).
- **Every age**: every event card has the tribal, medieval, industrial and spacer forms and one for any colony; the council's
  openings take the colony's means (`[lowtech]`, `[!lowtech]`); world events and camps take their people's age.
- **The gods are unseen**: a card's title names a god only through `Gods.CardName` (the colony knows it was that god), its
  text never does; what people say is their own guess with a doubter's word beside it; the book keeps it in its witness's
  words. No council question, event, camp or world event names a god.
- **The colony is the family**: nothing reads kin, houses or lines; who is asked is chosen by skill, mood, age or liking.
- **Harm**: none of the 31 hurts anyone by its own doing. A hunted animal may turn as in any hunt; the lean winter's hungry
  hunter is the living land's own (`Nature/WildHunt.cs`, through the shared harm budget), and the event only answers it.
- **Plain words** for event cards, messages and the gods' cards; the **flavour style** for council questions, camps and world
  events; spoken lines one sentence each; no countdown, no em dash, no exclamation mark.
- **The full mod pool**, from `docs/player-mods` active rows, by name and softly, the game's own after: Vanilla Fishing
  Expanded's eel then Odyssey's catfish and tilapia, Medieval 2's wine and Brewing's cider then the game's beer, the game's
  wool, pork, pemmican, chocolate and cat, any mod's forge or smithy by its name. `poolcheck` OK.

---

## Events on the map (R9W-E1 to R9W-E8)

`Defs/IncidentDefs/Rimfolk_Round9_Events_World.xml`, `Defs/ThoughtDefs/Rimfolk_Round9_Events_World_Thoughts.xml`; worker
`HappeningWorker_R9W` and readings `R9WEvents` in `Source/ColonyCouncil/Happenings/Round9World.cs`; rules in `R9WMath`.

- **R9W-E1. A plant from another land** (spring to fall; the living land's newcomers: a plant kind come from another land,
  still new, three or more near the colony): its ripe plants marked for the growers to pick (A looks it over, Plants), or all
  of it near the colony marked for cutting so it doesn't take hold (B, Plants); or it grows where it likes.
- **R9W-E2. The birds gathering to go** (late fall, the afternoon and evening; a cold or snowy winter ahead, as the living
  land sends its birds away; five or more of one bird kind on the land): a hunting party after them, or the colony out in
  the open at dusk to watch them go (a gathering); or they leave in peace.
- **R9W-E3. Fog down the hills** (hills or mountains, fog, toward evening; someone of the colony out on the land): A keeps a
  light at the gate (a torch set there and a watch kept by it), or everyone out on the land is called in and walks home; or
  they find their own way.
- **R9W-E4. The wreck at low tide** (the coast, first light): A and B wade out and come back with what they could carry
  (100 to 180 silver's worth of the colony's own age's things), or A alone, quickly (70 to 120, and a good mood); or the sea
  takes it back.
- **R9W-E5. The cold came early** (the climate's cold fall, or the fall of a year without a summer; crops still standing): a
  work party at the harvest, or at the woodpile; or the usual work.
- **R9W-E6. Drifted in** (winter, first light; snow drifted against a door to the outside): the snow-clearing area marked and
  a work party of four with shovels, or the paths by the doors only and two; or wait for the wind to drop.
- **R9W-E7. Grazers in the crops at night** (summer and fall, night; wild grazers in or by the colony's fields): B walks out,
  the grazers run off the land, and B keeps a watch at the field until dawn; or the hunters go out after the biggest; or they
  eat what they like.
- **R9W-E8. The lean winter** (winter, dusk; a lean year or hard winter of the wild, a hunter of the land near the colony or
  the living land's hungry hunter itself): torches round the walls for the night (and the colony feels the safer), or the
  animals brought in to the barn and pens before dark (A, Animals); or trust the walls.

## Council questions (R9W-C1 to R9W-C8)

`Defs/DilemmaDefs/Rimfolk_Round9_Council_World.xml` (with their memories), `Source/ColonyCouncil/Dilemmas/
DilemmaWorkers_Round9World.cs` (`R9WContext`, `R9WCouncil`, the workers `DilemmaWorker_R9W*` and the effects `R9WDig`,
`R9WPlantFelled`, `R9WScrub`, `R9WFenceBank`). The third answer of each is the plain refusal, the default.

| | Asked when | A, B | Answers, on the map |
|---|---|---|---|
| C1 the long dark | a winter evening on cold land (a cold tile, the tundra, the northern forest) | the lowest in mood; the highest | torches by every door, lit at dusk; a fire outside this evening with everyone round it; the dark is part of winter |
| C2 which trees for the winter | fall, the woodpile short of the winter's want, trees by the walls and wild trees out on the land | the best woodcutter; one whose faith holds felling wrong, else the eldest | the trees by the walls marked for the cutters; the wild trees further out marked; make do |
| C3 a cellar in the hill | hills or mountains, a warm season, food spoiling in warm stores, bare rock near | the cook; the best miner | a cold room's worth of rock (nine cells) marked for the miners; a niche (four); the stores stay as they are |
| C4 the beachcomber | the coast, first light, not winter | the youngest grown; the one fondest of them | A walks the shore (a search, 50 to 100 silver's worth); A and B together (70 to 130); the work comes first |
| C5 the felled ground | the living land keeps a patch the colony felled near it, still grass or brush, with open ground | the best grower; the best woodcutter | young trees of the kind that stood there planted, one each by A, B and a few more; the scrub marked for cutting; let the land take it back |
| C6 the herd on the hills | fall on high ground, three or more of the herd out past the home ground, the cold coming | the best with animals; another | a work party brings the herd down; hay carried up and set down by them; they come down when they're cold |
| C7 the children and the water | a hot summer day, water near, children (Biotech) | the grown-up fondest of the children; the eldest | the children's afternoon in the shallows with A (a gathering); a fence marked along the water's edge for the builders; children learn as children do |
| C8 more fruit than anyone can eat | summer or fall, 80 or more fruit and greens spoiling within three days | the cook; a gourmand, else the hungriest | a pemmican bill at the stove; a feast tonight (thirty raw food into it); let the rest go |

## Happenings of the gods (R9W-G1 to R9W-G6)

New `OwnHappening` values after the content round 8's `MogMouser`, so a save's list keeps its order. Code:
`Gods/OnMap/OwnRound9.cs` (`R9GGods`, `R9GLand`), `Gods/OnMap/Between/BetweenRound9.cs` (`CirrusFireRain`,
`BellwetherNaming`, `SmoulderForgeNight`); rules in `Happenings/Round9WorldMath.cs` (`OwnHappeningsMath.Round9PaceOf` and each trigger); words in
`Languages/English/Keyed/Rimfolk_Round9_World.xml` (`CC_GodR9_*` on the land, the frame's `CC_GodB_*` between); what people
say in `Defs/GodDefs/Rimfolk_Round9_Gods.xml`; dev actions in `Gods/OwnRound9Debug.cs` and `Gods/OwnBetweenDebug.cs`.

**When a god involves itself** (the player, 2 December 2026: "they should not always be too common by default ... it should
also be dynamic depending on what happens in the game, whether the god wants to involve themselves"). Each of the six comes
only for a reason of its god's own on the map (a deed in its domain or its season's state), only where someone of the colony
holds that god (one who leans toward it at least, not a scoffer), more strongly for two who hold it or by its place (a
shrine, an altar: `GodPlaces.PlacesOf`), on the gods' pace with a low base chance (a gap of 15 to 40 days, a mean of 4 to 12
days once free; for an ordinary reason under three in ten a day even at its most). Every one asks one door for its chance,
`R9GGods.Calls` (`Gods/OnMap/OwnRound9.cs`), so a shared rule of a god's will can be put in at that one call. The three on the
land go to gods with room under the five on the land the older rounds keep each god to (Helios 4, Murmur 4, Tamiu 3 before).
The reasons:

| | God | Its reason (the trigger, in `Round9WorldMath.cs`) | What happens on the map |
|---|---|---|---|
| R9W-G1 the saplings taken (`HeliosSaplings`) | Helios | `SaplingsTrigger`: a clear sunrise in the growing season, three or more young trees the colony planted by hand; strongly on ground it felled (the living land's felled patch), by two holders or his place | up to a dozen of the planted trees a season's growth taller (never past a young tree), the sun's own look at each; the first to see it says so |
| R9W-G2 the spring on the hillside (`MurmurSpring`) | Murmur | `SpringTrigger`: dawn, eight dry days or more, natural open ground out past the colony; strongly on high ground, by two holders or its place | two to four cells of clear shallow water where the ground was dry, at the foot of a rock face where there is one; water signs and a bubbling sound |
| R9W-G3 the stray cat on the doorstep (`MogStrayCat`) | Tamiu | `StrayCatTrigger`: dawn after a hard cold night (five below or colder), a door of the colony's to the open, the colony keeping two cats at most; strongly in bitter cold (fifteen below), by two holders or her place | a cat (the game's) found sitting at the door, frost sparkles and a gold light about it, and it stays: the colony's own now; the first to see it says so |
| R9W-G4 the rain on the fire (`CirrusFireRain`) | Cirrus | `FireRainTrigger`: two of the colony beating out fires a few steps apart, three or more of the game's fires on or near the home ground, no rain falling; strongly when one of the two holds the sky | rain out of a clear sky (snow in a frost), the game's fires going out in it; the storm's drips over the fire; the two say a word each and come away closer |
| R9W-G5 the newborn named (`BellwetherNaming`) | Bellwether | `NamingTrigger`: a newborn of the colony's herd (under eighteen hours), the two best with animals free; strongly when one of them holds him | both walk to the newborn and stand over it; it is given a name (the game's own animal names) if it had none; each learns Animals (150); they come away closer |
| R9W-G6 the forge at night (`SmoulderForgeNight`) | Smoulder | `ForgeTrigger`: someone of the colony working a bill at a forge or smithy (any mod's) between eight at night and one; another awake and free nearby who knows less crafting; strongly when the smith holds him | the watcher walks over and stays to watch, sparks at the forge; the watcher learns Crafting (300); they come away closer |

Not duplicates of: the field ripe at a hot noon, the first fruit, the sun shaft on a gray day (Helios); the song for rain,
the water giving back, the frogs, the fish in the rain (Murmur); the cat by the dying, the cat crying by a body far out, the
cat on the graves, the cat in the stores (Tamiu); the falling star, the aurora, the thunder over the hills, the two watchers
(Cirrus); the newborn warm in the snow, the old horn's tale (Bellwether); the praise at a masterwork, the near miss
(Smoulder). Hollin, Morel and Cirrus already had five on the land each, so Morel's logs left in the wet and Hollin's
saplings were not added on the land: the saplings went to the sun, and the rain on the fire became Cirrus's between the two
who fight it.

## World events (R9W-W1 to R9W-W5)

`Defs/WorldSituationDefs/Rimfolk_Round9_World.xml`, `Source/ColonyCouncil/World/Variety/WorldRound9.cs` (workers
`SituationWorker_R9W*`, the goods effect `WorldEffect_R9WGoods`).

- **R9W-W1. The pass closing** (`pass`; hills or mountains, the fall and the start of winter): the last carters down sell
  their load at the gate for about six tenths of its worth (pemmican, cloth, medicine or components by their people's age,
  carried in by them), or take a meal and a night by the colony's wall; later the town behind the pass asks to buy sixty raw
  food for the winter, or to have it as a gift. Endings: through the winter (helped), or a hungry winter.
- **R9W-W2. A year of game** (`gameyear`; after the land's own boom: a grazer or small game kind at 1.6 times its usual or
  more, not winter): their hunt master asks the colony's best shot to the great hunt (the far errand, two days, Shooting,
  home with a share of the meat), or sells their smoked meat at the gate; later their hunters pass on the road.
- **R9W-W3. The pressing** (`pressing`; the fall, a land where fruit and grain grow): their press-master asks for one of the
  colony at the press (the far errand, two days, Plants, home with a share of the new drink: Medieval 2's wine, Brewing's
  cider, the game's beer by their age), or sells a cask; later their carts pass with the casks.
- **R9W-W4. The bog road** (`bogroad`; marsh or wet low land): the road-keepers ask for fifty logs, or the colony's best
  builder for a wage (the far errand, two days, Construction); a carter stuck on the colony's side sells the load, or takes a
  meal for the road round. Ending: the road laid again (the first traders over it come by the colony's gate), or sunk till
  the dry season.
- **R9W-W5. The frost fair** (`frostfair`; winter, a river or a lake, a tile cold enough for hard ice): the herald invites one
  of the colony for two days (the far errand, Social, home with a few things bought: beer or pemmican, chocolate in the later
  ages), or buys sixty logs for the braziers at 1.6 times their worth, taken at the gate.

## Camps (R9W-K1 to R9W-K4)

`Defs/CampDefs/Rimfolk_Round9_Camps_World.xml`, `Source/ColonyCouncil/Camps/CampRound9World.cs` (workers `CampWorker_R9W*`).

- **R9W-K1. Shepherds** (hills or mountains, spring to fall): a family with sheep or goats and a dog; by day one tends a sheep
  by their picket (it stands for it) or spins by the fire. Asks: a load of fleece (forty wool, carried to the gate); a lesson
  with the flock (Animals).
- **R9W-K2. Eel-trappers** (marsh or wet land, water near, above freezing): they set their traps along the water near their
  camp, a splash as they go. Asks: a basket of the catch (Vanilla Fishing Expanded's eels, else Odyssey's fish of still
  water); a lesson at the traps (Animals).
- **R9W-K3. Swineherds** (the fall, wooded land, twenty grown trees or more): their pigs root under the trees; by day one minds
  a pig by their picket. Asks: a side of pork; their fee for the pannage (fifty silver set out at their camp); a lesson with
  the pigs (Animals).
- **R9W-K4. Naturalists** (spring to fall, when the living land has newcomers, or a boom of game): by day one walks out to a
  newcomer plant (else a wild beast) and sketches it. Asks: A guides them round (a lesson by their side, Intellectual, and
  forty silver for the guiding); A learns the plants with them (Plants).

---

## Files

New: `Defs/IncidentDefs/Rimfolk_Round9_Events_World.xml`, `Defs/ThoughtDefs/Rimfolk_Round9_Events_World_Thoughts.xml`,
`Defs/DilemmaDefs/Rimfolk_Round9_Council_World.xml`, `Defs/GodDefs/Rimfolk_Round9_Gods.xml`,
`Defs/WorldSituationDefs/Rimfolk_Round9_World.xml`, `Defs/CampDefs/Rimfolk_Round9_Camps_World.xml`,
`Languages/English/Keyed/Rimfolk_Round9_World.xml` (`CC_R9W_*`, `CC_GodR9_*`, the frame's `CC_GodB_*`),
`Source/ColonyCouncil/Happenings/Round9World.cs`, `Source/ColonyCouncil/Happenings/Round9WorldMath.cs`,
`Source/ColonyCouncil/Dilemmas/DilemmaWorkers_Round9World.cs`, `Source/ColonyCouncil/Gods/OnMap/OwnRound9.cs`,
`Source/ColonyCouncil/Gods/OnMap/Between/BetweenRound9.cs`, `Source/ColonyCouncil/Gods/OwnRound9Debug.cs`,
`Source/ColonyCouncil/World/Variety/WorldRound9.cs`, `Source/ColonyCouncil/Camps/CampRound9World.cs`,
`Tools/Tests/Round9WorldTests.cs`, this page.

Shared, a few lines each: `Gods/OnMap/OwnHappeningsMath.cs` (the six at the end of the list, `PaceOf`),
`Gods/OnMap/OwnBetweenMath.cs` (`IsBetween`, `BetweenPaceOf`), `Gods/OnMap/Round8GodsCouncilMath.cs` (`IsRound8` stops before
the ninth round's), `Gods/OnMap/OwnSeven.cs` (the hour), `Gods/OnMap/Between/Between.cs` (the frame's list),
`Gods/OwnBetweenDebug.cs` (three dev actions), `Gods/Touch/GodTouchMath.cs` (`CC_GodR9_Saw_`), `Text/Facts/FactsMath.cs` (the four
camps' facts tags), `Defs/AlmanacArticleDefs/Almanac_Camps.xml` and `Almanac_WorldSituations.xml` (a section each; no keyword
changed), `Tools/playout_audit.py` (the round's effects), `Tools/playout_skips.txt` (twelve told-after lines and refusals),
`Tools/world_impact_audit.py` (the goods effect), `Tools/save_estimate.py` (one entry a happening: 124),
`Tools/Tests/Tests.csproj`, `Tools/Tests/Program.cs`, and the counts and lists in `GodsBetweenTests` (51 between),
`OwnHappeningsSevenTests` and `Round8GodsCouncilTests` (the ninth round's come after), `OwnHappeningsTests` (the dev actions'
file), `FarErrandTests` (the four answers that send a colonist to a far town), `CampWordsSaidTests` (the four workers' moments).

## Not tried in the game

Nothing of the round has run in the game; the build, the def validator, the tests and the audits pass. Worth watching:

- How often each event's state comes on the player's land: a newcomer plant (needs the climate to have turned and a wave to
  have come), the birds gathering in late fall before a cold winter, fog on hills at evening, the climate's cold fall.
- The wreck's search along the water on a coast map (the search's own "along the water"), and that the shore found is the sea.
- The drifted doors: the snow depth read beside each outer door after a windy snowy night.
- Grazers sent off the land at night (the game's exit) while B walks out to keep the watch at the field.
- The council's cold room: the rock cells chosen beside open ground near the colony's middle (a block, as the rock allows).
- The fence along the bank: the game's fence placed on land cells beside water (stuff: wood where it can be).
- The young trees planted on felled ground (one each, OnMapTimed's planting) and whether the patch's open cells accept them.
- The gods' spring: the shallow water set on dry ground; the living land's still water may draw it back in the same dry
  spell like any small pond (`LandWater`).
- The rain on a fire: two firefighters seen at the hour's look (a quick fire may be out before it), and the game's weather
  changed while the land's climate leans its own; the rain may give way sooner than a natural one.
- The stray cat: a cat (the game's) made the colony's at the door; whether a pen or an animal zone keeps it.
- The newborn named with the game's animal names, and the forge watcher on a smithy of a mod (any def whose name has Smith or
  Forge).
- The camps' work moments at their own beasts and at the water; the naturalists' sketching walk to a newcomer plant.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

None of the 31 needs a mod the player hasn't enabled. Of the subscribed mods that are off:

- **Medieval Total Rim: Animals** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; catalogued for 1.6 and
  1.7): its breeds of sheep, pigs and herding dogs would let the shepherds and the swineherds bring their own animals (picked
  by name, softly, if the player enables it), and its cattle and horses more grazers for the fields at night.
