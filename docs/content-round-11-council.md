# Content round 11, the council's questions and the events on the map (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going until
i have no tokens", and earlier: more content in the existing categories, "except maybe decrees, since too many makes it
confusing". This part (prefix R11C) adds ten council questions and eight events on the map, inside the frames that exist:
`DilemmaDef`s with a worker each, and events told from data (`HappeningWorker_Setting`, through `HappeningWorker_R11C`). No new
system, window, setting, saved collection or `Sched` offset; no decree and no happening of the gods.

What makes this round different: the answers are trade-offs the game keeps (goods, silver, work done, skills, goodwill, the
land, a building or a zone, a risk), not moods. A mood comes with a few answers, at most two points for at most three days,
and is never the point; four of the round's seventeen memories are good ones. Each trigger was measured on real land (the
player's newest save, a hot jungle at day 25, and the game's own kind of weather), so none waits for a season that comes once
in ten years.

## What there was, and the gaps chosen

Counted from the defs before this round (361 council questions, 593 events with answers of every frame).

| | Council's questions | Events on the map |
|---|---|---|
| By season | any time 318; spring 15, summer 15 (and 18 of a summer that never ends), fall 15, **winter 13** (and 12) | any time 526; spring 30, summer 28 (and 26), fall 30, **winter 19** (and 15) |
| Lines for a land | **jungle 2, swamp 2, river 1, forest 1, desert 3, hills 0**, tundra 2, boreal 4, mountains 3, coast 3, hot 0, grassland 0 | **jungle 1, hot 1, dry 1, lake 1, hills 0**, swamp 5, river 6, forest 6, tundra 6 |
| By age | the colony's means (`[lowtech]` 146, `[!lowtech]` 50); **no question had the tribal, medieval, industrial and spacer forms together**; spacer 3, industrial 2, tribal 2 | all four forms in 40 |
| By subject (keyword count, each item's main subject) | food 54, building 33, work 32, animals 29, faith 25, the neighbours 21, health 20, the land 16, weather 15, guests 15, fields 14, **trade and goods 13, raids 12, death 11, children 10, the colony's ties 8, learning 7, prisoners 7** | the neighbours 86, trade and goods 111, guests 46, animals 40, the land 38, death 37, food 36, raids 33, fields 27, weather 26, health 20, **building 19, work 18, children 13, learning 11, faith 11, the colony's ties 7, prisoners 1** |

Subjects no question or event had: rich soil, the colony's own herd in its crops, wood against stone round a cooking fire,
the butchering done in the kitchen, the rough stone of the rooms, a path to the fields, a carcass lying near the colony, a
prisoner's bargain, the wet getting into the colony's timber, the stores full, a weapon carried worn thin, spare arms in the
stores, a gift to a people cool to the colony, the growers' idle winter. So the round fills: the later ages' own forms in the
council (every opening now in all four ages), the lands the council had least of (the jungle, the marsh, the river, the
desert, the hills, the forest, the grassland; and the tundra, the northern forest and the mountains again), winter, and the
thin subjects (prisoners, building and materials, trade and goods, fields, learning, work).

## The rules on every item

- **Trade-offs the game keeps.** `python3 Tools/impact_audit.py --filter R11C`: events 24 answers, none flavour-only, thin or
  empty; council 30 answers, the nine flavour-only and the one empty are the plain refusals; no words that promise more. By
  `dilemma_balance`'s measure the only answers dominated are two plain refusals; none easy.
- **Plays out on the map, nobody held.** Zones, blueprints and designations for the game's own growers, builders and haulers;
  bills at the colony's own benches; their people's couriers at the gate (`Couriers`); walks and carries through the gods'
  frame's one door (`OwnHappenings.Job`, `GoTo`, never one drafted, in a break, down or on the player's order); play-outs of
  the frame (a work party, a hunt, a lesson). An answer that sends someone for their skill trains it (the game's own work
  trains the rest).
- **Waits out a fight.** The council's schedule and the storyteller's draw already wait until a fight at the colony is over
  (`Dilemmas.Hourly`, `IncidentWorker_Happening.ChanceFactorNow`); every item is in one of those frames.
- **Harm.** Nothing here hurts anyone by its own doing. The mild day's hunt is the game's own hunting: a hunted animal may turn
  as in any hunt, named under the answer (`Harm/HuntsBite.cs`, the shared budget). The wet in the timbers takes a share of a
  few wooden walls' strength (never below half), shown where it happens.
- **Quiet Wonders' effects** where something shows, the game's own when it returns nothing: carrion birds over the carcass,
  pollen over the wild herbs, crumbs and drips at the rotting walls, drips of meltwater on the mild day, seed puffs on a new
  field, dust where the cache is uncovered.
- **Every age.** Every opening has the tribal, medieval, industrial and spacer forms and one for any colony; the cool people's
  question also has their own age's forms (`[theirTribal]` and on).
- **The gods are unseen** (none named, none meant). **The colony is the family** (nothing reads kin or houses; who is asked
  is chosen by skill, age or the work). **Plain words** for event cards and messages; the **flavour style** of before the
  plain pass for the council's questions. No countdown, no em dash, no exclamation mark.
- **The full mod pool**, by what a thing is rather than its name: any mod's rich soil (by fertility), any mod's stone blocks
  and the floors made of them (More Floors' among them), any wild plant whose harvest is medicine, any egg that hatches, any
  weapon, any butcher's bench or apparel-burning fire; the game's healroot first for the bed at home, its plank floor and
  fence by name. `python3 Tools/poolcheck.py` is OK.

---

## Ten council questions (R11C-C1 to R11C-C10)

`Defs/DilemmaDefs/Rimfolk_Round11_Council.xml` (with their memories), `Source/ColonyCouncil/Dilemmas/DilemmaWorkers_Round11Council.cs`
(`R11CContext`, `R11CCouncil`, the workers `DilemmaWorker_R11C*` and the effects). The third answer of each is the plain
refusal, the default.

| | Asked when (and how often it holds) | Answers, on the map |
|---|---|---|
| C1 the rich ground | out of winter, the colony farms, rich soil (well above the fields' own) in a piece of 16 cells or more within 70 of the fields. **Holds** on the player's jungle (a 17-cell piece 52 cells out, of 142 rich cells in reach) and wherever the game lays rich soil (forests, jungles, marsh edges, river banks, Odyssey's fertile land) | a field of up to 30 cells on the rich ground for the main crop (the growers clear what grows there) and a sowing party of three; or a smaller field of up to 20 cells beside the fields, a party of two; or the fields stay as they are |
| C2 wood or stone | the room with the cooking fire has four or more wooden walls, and 40 stone blocks of one kind are stored. Common in a low-tech colony's first years; the player's map has 61 wooden walls and 35 blocks (just short now) | the wooden walls round the fire rebuilt in stone (the game's replacing, up to 12); or the kitchen floor laid in stone tiles (up to 24 cells, a floor that cleans); or wood will do |
| C3 the growers' winter | winter, the fields bare (four crops growing at most), a grower of Plants 4 or more. **Every winter** on land with four seasons (a quarter of each year); never on land without winter | a lesson at the crafter's bench (Crafting); or the grower with the builders (a work party at building, mending and roofs, Construction); or they find their own work |
| C4 a gift for cool neighbours | a people at peace but cool to the colony (goodwill -40 to 20) with a town, and 160 raw food or a fine piece (art, or excellent or better) in the stores. Most worlds have such a people at any time | a cart of 80 raw food their courier collects (goodwill +8, Social); or the finest piece in the stores (goodwill +8 to +18 by its worth, Social); or let them be |
| C5 the path to the fields | eight or more bare cells between the nearest outer door and the biggest field, after rain on three of seven days or across mud, marsh or soft sand, and blocks or wood for it. Holds where the fields lie out from the walls; not on the player's map (the field is four cells from its door) | a flagstone path of the colony's blocks (up to 30 cells); or a plank walk; or the track will do |
| C6 the rough stone | twelve or more cells of rough natural stone floor in the bedrooms, the dining room and the hall. Holds for colonies on hills and mountains that live on the bare rock; not on the player's map | the floors smoothed (up to 40 cells); or the rock walls of the dining room and the hall smoothed (up to 24); or rough will do |
| C7 the butcher's block | a butcher's table or spot in the same indoor room as a cooking table. A common early layout; not on the player's map (the table is nine cells from the stove) | the table moved out by the game's own reinstalling (a spot is marked anew and the old one taken down) to a work room or the open ground; or a work party scrubs the kitchen from the butcher's block outward (Cooking); or it stays |
| C8 the spare arms | four or more weapons in the stores that nobody carries (never a bound one). After a few raids most colonies; the player's map has two | up to six given to a people at peace (their courier collects them; goodwill +5 to +15 by their worth); or the best fighter drills the youngest with them (a lesson in that fighter's own skill); or they are kept |
| C9 the herd in the crops | one of the colony's own grazers stands in a field with ten crops or more growing. Daily with a herd left to roam | a fence marked round the field (up to 48 cells; people step over it, animals can't); or the handler and another walk the herd into the pen (Animals); or let them have a few rows |
| C10 sent for it | no trader at the colony, a people at peace with a town, and the colony short now: two doses of medicine or fewer with someone to tend, food for two days or less, 20 steel or less with building waiting for it, a component or none with something broken down. Comes with the shortage | a runner pays their price (the goods' worth and 30% more, in silver), their people bring 6 medicine, 60 food, 60 steel or 3 components; or asked as a favour of a people at 20 or more (their goodwill -8); or make do |

## Eight events on the map (R11C-E1 to R11C-E8)

`Defs/IncidentDefs/Rimfolk_Round11_Events.xml`; worker `HappeningWorker_R11C`, readings `R11CEvents` and the effects in
`Source/ColonyCouncil/Happenings/Round11Events.cs`; rules in `R11CMath` (`Happenings/Round11CouncilMath.cs`).

| | When (and how often it holds) | Answers, on the map |
|---|---|---|
| E1 a carcass near the colony | a dead wild animal of body size 0.4 or more within 45 cells of the middle, fresh (or a big one starting to rot), never dried out. The player's map at day 25 holds eleven dead wild animals, two within reach (a rotting tapir 37 cells out) | an order at the butcher's for that body, first in line (fresh only); or A drags it out 30 cells past the colony's ground (the game's own carrying); or it is left |
| E2 a prisoner's bargain | a prisoner of a people at war with the colony, awake and not about to join. After most raids; none on the player's map now | let them go (the game's own release) and A and B walk out to the place named, where their band's goods lie (160 to 280 silver's worth; one time in four it was a lie and nothing is there); or keep them and look anyway (a little over half the goods, or nothing, the letter tells which); or no bargain |
| E3 wild healing herbs | two or more ripe wild plants whose harvest is medicine within 90 cells, outside any field. The player's map holds four ripe wild healroot, the nearest 80 cells out | all of them marked for picking (up to 12); or a bed of the colony's own healroot planted by the fields by B's hands (Plants 8, the game's own learning) and half the wild ones picked, the rest left to seed; or leave them |
| E4 rot in the timbers | rain on five of the last eight days, 16 C or warmer, three or more wooden walls or doors open to the weather. **The player's jungle record holds it on 6 of its last 18 days** (11 wet days of 25); any warm wet land in its wet season. As it comes, up to six of them lose 12 to 24% of their strength (never below half), crumbs and drips shown | a work party mends them (Construction); or the worst of the walls marked to be rebuilt in stone; or wait for the dry weather |
| E5 a mild day in winter | winter, 2 C or warmer between 9 and 14 o'clock after frosty nights (below -2 C) on two of the last five days, and work waiting outside (building, mending, or a woodpile under 400). On the game's kind of weather: **every winter on temperate land** (74% of winter days), 91% of cool temperate winters, 79% of warm temperate ones; never in the boreal and tundra cold, nor on land without winter | the builders out for the day's building, mending and roofs (a work party of four, Construction); or a hunting party of two (the game's own hunting, Shooting); or work as usual |
| E6 eggs that could hatch | three or more fertile eggs lying where it is warm enough for them to hatch, and a people at peace. Colonies with egg layers; none on the player's map now | kept where they lie, forbidden to the cooks, to hatch by the game's own clock (Animals); or sold from the stores to that people at 15% over their worth (their courier); or to the kitchen |
| E7 the stores are full | the colony's stores (not its dumping grounds) 85% full and ten stacks or more lying about the home. Comes as a colony outgrows its first stockpiles; not on the player's map now (12 of 37 store cells taken) | a new store of up to 24 cells in a roofed room that is no one's bedroom, else beside the old one; or a clear-out: the worn-out clothes in the stores (under half their strength) burned at the colony's crematorium or fire, first in line; or let it lie |
| E8 a weapon worn thin | one of the colony's grown people carries a weapon at half its strength or less (never a bound one). Comes with looted weapons | a new one ordered at a bench that makes it, first in line (Crafting); or A takes up the best sound spare of the same kind from the stores (the game's own equipping); or carry it as it is |

## Measured

- `python3 Tools/impact_audit.py --filter R11C`: no answer flavour-only, thin or empty but the plain refusals; no promise.
- `dilemma_balance`'s measure (`--print balance`): only two plain refusals dominated (the growers' winter, the mild day).
- `python3 Tools/playout_audit.py`: no candidates (the round's effects in its list, three refusals in the skip list).
- Def validator 0 errors; labelcheck, poolcheck, interaction audit, save estimate (`--strict`), almanaccheck all clean.
- The triggers: from the player's save (`Eastern Menistan.rws`, read as text: the terrain grid for the rich soil, its zones,
  things and weather record) and, for the mild winter day, the game's own kind of daily temperature (the season's mean, the
  sun's swing and the day-to-day drift) over 400 winters on five lands. The numbers are in the tables above.

## Files

New: `Defs/DilemmaDefs/Rimfolk_Round11_Council.xml`, `Defs/IncidentDefs/Rimfolk_Round11_Events.xml`,
`Languages/English/Keyed/Rimfolk_Round11_Council.xml` (`CC_R11C_*`), `Source/ColonyCouncil/Dilemmas/DilemmaWorkers_Round11Council.cs`,
`Source/ColonyCouncil/Happenings/Round11Events.cs`, `Source/ColonyCouncil/Happenings/Round11CouncilMath.cs`,
`Tools/Tests/Round11CouncilTests.cs`, this page.

Shared, appended: `Tools/Tests/Tests.csproj` (the math linked), `Tools/Tests/Program.cs` (the test registered),
`Tools/playout_audit.py` (the round's effects), `Tools/playout_skips.txt` (three refusals).

## Not tried in the game

Nothing of the round has run in the game; the build, the def validator, the tests and the audits pass. Worth watching:

- The stone walls over wooden ones: the game's replacing blueprint over an existing wall, and the builders taking it down and
  putting the stone one up (the answer is greyed out if the game won't take the blueprint there).
- The new field on rich ground under trees: the growers cutting the trees in it before they sow.
- The butcher's table reinstalled in another room with its orders; a butcher's spot marked anew and the old taken down.
- The fence round a field: whether the herd stays out and the growers step over it.
- The carcass dragged out (the game's carrying to a cell out on the land) and the butchering order for that one body.
- The prisoner let go walking home, and the two walking out to the cache and the haulers bringing it in.
- The healroot bed planted by hand (OnMapTimed's planting) and kept as a field.
- The rot's share of the walls' strength, and the repair party finding them.
- The eggs kept where they lie hatching (the game's own hatching in a warm store), and the egg sale from the stores.
- The clear-out's order at a fire with the strength range (under half), and the spare weapon taken up.
- The mild winter day's frost record (nights below -2 C) on a real temperate map.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

None of the eighteen needs a mod the player hasn't enabled. Of the subscribed mods that are off:

- **Outland - More Floors** (https://steamcommunity.com/sharedfiles/filedetails/?id=2873199953; 1.4 to 1.7, kept up): more
  stone floors; the path and the kitchen floor take any floor made of the colony's blocks, so its stone floors would be
  laid by themselves once it is on (the game's tiles and flagstone are picked first by name).
- **Gerrymon's Misc Props: Fences** (https://steamcommunity.com/sharedfiles/filedetails/?id=3797400517; 1.6 and 1.7): more
  looks for fences; the herd's fence is the game's own by name, so Rimfolk would need a line to pick one of its fences.
- **Medieval Walls** (https://steamcommunity.com/sharedfiles/filedetails/?id=2883913520): medieval stone walls for the
  question of wood or stone, but it is catalogued only up to 1.6, not the 1.7 the player plays.
