# Content round 8: events on the map, visitors, missions and encounters (28 November 2026)

Built on the player's go of 28 November 2026: "add more content in the categories you listed ... except maybe decrees, since
too many makes it confusing", and the same day: "content round then please". This part is one of four built side by side;
it holds eighteen items in the frames there are: eight events on the map, three callers at the gate, two small troubles of
visitors, three encounters and two missions. No new system, window, setting, saved collection or `Sched` offset, and no
decree.

## What there was, and where it was thin

Counted on 28 November 2026 from the defs, before this round (Rimfolk's events are the IncidentDefs with a
`HappeningExtension`; the peoples' own, the missions and storylines, and the storyteller's batch counted apart).

| Frame | What it holds | Thin |
|---|---|---|
| Events on the map | 263 (Nature 74, Visitors 105, Challenge 45, Past 27, Battle 12); besides them 170 of the peoples', 117 missions and storylines, 29 of the storyteller's batch | By season: 217 any season, spring 23, summer 20 (and 19 of a summer that never ends), autumn 22, **winter 12** (and 8 of a winter that never ends). The weather record asked by 16 (rain 7, a dry spell 3, a storm 3, **snow 2, frost 1**). Lines written for a land: **desert 1, jungle 1**, marsh 2, tundra 3, cold 6, hot 1, river 4, forest 3, **coast 0** (round 3's seals and round 4's shore choose the coast in code), hills 0. Lines for an hour: **night 1, dawn 1, evening 0**. Lines by age: tribal 52, medieval 42, industrial 41, spacer 41, low-tech 160, high-tech 138; 4 events kept to one age. **None read the living land's new state** (the climate's season, the still water drawn back or swollen, the wild numbers): only council questions and the wild's own happenings do |
| Callers at the gate told from data | 32 (the callers, the fourth round of neighbours, round 6's callers, the review's three offers) | 30 of any land (one a river's, one a cold land's: the carter); 28 of any season; none of the coast, the hills or the snow |
| Small troubles (nuisances) | 26, every one of the home itself | **None brought by visitors**; 5 with an effect beyond the mood |
| Encounters | 293 (visitors 140, wild 69, traders 28, pets 25, the rest few) | By land: 252 any, coast 9, swamp 5, tundra 4, **desert 3, jungle 2**; **20 of the night** (52 of the day only) |
| Missions and storylines | 117, every card of any season | Forms by season: spring 8, summer 9 (and 9), autumn 5, **winter 2** (and 1); none for the cold months as such |

So the round fills: winter and the night, the desert, the jungle, the coast and the cold lands, the hills; the ages other
than the medieval (every card opens in the tribal, medieval, industrial and spacer forms, and a form for any colony; the
callers come from a people of about the colony's age; the missions are asked in the asking people's own form and their
goods follow the colony's means); and the living land's new state where it fits (four events read it).

## The rules on every item

- **The frames there are.** The events are told from data (`HappeningWorker_Setting`), through `HappeningWorker_R8E`, which
  adds one reading of the map or the living land's record (`R8ESetting.need`: ripe crops in a hot summer, the land's own egg
  layers by the water, still water drawn back, a boom of game, a winter without snow, wild growth in the home area, hungry
  grazers, a warm spring, a seam of ore, the sea's fish) and what it found for the letter ({TALE}, {BEAST}, the animal, the
  place). The callers are told from data; the troubles are `NuisanceDef`s with a check of their own; the encounters
  `EncounterDef`s; the missions `MissionHands` and `MissionDelivery`.
- **A real effect, every answer but the plain refusal.** `python3 Tools/impact_audit.py --filter R8E`: none flavour-only,
  thin or empty; the only answers `dilemma_balance` marks dominated are the plain refusals ("Work the fields at the usual
  hours", "Send them on"), as for most events (a work party counts in the measure as a gain). The visitors' audit reads the
  three callers' every answer as items, skill, goodwill or work on the map, and both troubles as costing rest.
- **Where it plays out.** A work party at the harvest after dark, the sowing, the felling, the mending or the cutting back; a
  search along the water that comes home with what it found (eggs, stranded fish), at the feet of whoever found it; a hunting
  party after the kind that booms, or one starving animal marked for the hunters; hay carried out through the snow and set
  down in front of the animal; trees, growth and a seam of ore marked for the game's own cutting and mining; a lesson at the
  visitor's side; a young dog handed over; the catch set down at the gate; a walk out to the seam; a gathering outdoors. Who
  goes is the play-outs' own: never anyone drafted, in a break, downed or on the player's order (`PlayOuts.Interruptible`).
  An answer that sends someone for their skill trains it.
- **Every age.** As above; nothing is switched off for an age; the Empire keeps its own titles and honour in the missions.
- **The gods are unseen.** No item names or means a god.
- **The colony is the family.** Nothing reads kin, houses or lines; who is asked is chosen by skill.
- **Harm.** None of the eighteen hurts anyone by its own doing. Game marked for the hunters is the game's own hunting, and a
  hunted animal may turn as in any hunt (named under the answer, through the shared budget: `Harm/HuntsBite.cs`).
- **No countdown** in any line; no em dashes or exclamation marks. **Text:** plain, neutral words (event cards, encounters,
  missions and the troubles keep to the plain rule; none of the eight flavour-style parts is touched).
- **Mods:** only `active` rows of `docs/player-mods/`, by name and softly: the pond's fish (Vanilla Fishing Expanded's perch,
  trout, eel and minnow, then Odyssey's tilapia, bass and catfish), the sea's fish (Vanilla Fishing Expanded's herring, mackerel
  and haddock, then Odyssey's cod, bluefish and flounder), the eggs of whatever birds and turtles the player's mods put on the
  land, the game for the hunters and the hungry grazers of every active mod, every active mod's ore in the rock.
  `python3 Tools/poolcheck.py` is OK.

---

## Events on the map (R8E-E1 to R8E-E8)

`Defs/IncidentDefs/Rimfolk_Round8_Events.xml`, worker and readings in `Source/ColonyCouncil/Happenings/Round8Events.cs`, rules in
`Round8EventsMath.cs`.

- **R8E-E1. The harvest by night** (summer; a hot land, a dry warm one, or a summer the climate made warm; ripe crops in the
  fields): everyone who can brings the crop in after sundown (a work party at the harvest, 19 to 23 o'clock), or two at first
  light; or the usual hours. The desert and the night.
- **R8E-E2. Eggs by the water** (spring; water near the colony; the land's own commonest egg-laying bird or turtle, never a
  hunter): A and B walk the water and come back with 8 to 14 of its eggs, or A alone takes a few from each nest (3 to 6, more
  practice); or the nests are left alone. A coast line among them.
- **R8E-E3. The pond drawn back** (the living land's still water: six cells or more drawn back to mud while the dry spell
  runs): A and B wade in and come back with 16 to 26 of the stranded fish, or A takes enough for a meal; or they are left.
- **R8E-E4. A year of plenty** (the wild numbers: small game or grazers at 1.6 times the land's usual or more, three seen): a
  hunting party after that kind first, or A walks B along their runs (a lesson); or they are left be.
- **R8E-E5. A winter without snow** (the climate's snowless winter on a land where snow usually lies; wild trees near): the
  eight nearest wild trees marked and a work party fells them and brings the logs in, or B and another mend walls, doors and
  roofs while it is dry; or the usual winter work. A faith that holds felling wrong is named under the felling.
- **R8E-E6. The jungle at the walls** (the jungle, after rain): up to thirty bushes, vines and young trees inside the home area
  (never a crop, a grown tree, a zone's or a ripe food plant; young trees only when no faith at home forbids felling) marked
  and cut back by a work party, or A shows B what in it is good to eat (twelve ripe wild plants marked for picking, a lesson);
  or it grows.
- **R8E-E7. Hungry in the deep snow** (winter, snow on three of the last five days; two or more wild grazers starving, in
  nobody's story): A carries thirty hay out and sets it down in front of the nearest, or that one is marked for the hunters;
  or they are left to the winter.
- **R8E-E8. An early spring** (the climate's warm spring; empty cells in the fields): a work party sows now, or the colony sits
  out in the first warm evening (a gathering outdoors, recreation); or the fields are sown in the colony's own time.

## Callers at the gate (R8E-C1 to R8E-C3)

`Defs/IncidentDefs/Rimfolk_Round8_Visitors_Callers.xml`. Each from a people of about the colony's age, an ordinary share of
the visitors' draw and not soon again; silence sends them on.

- **R8E-C1. A musher** (a cold land's winter): a young husky for silver, handed over; a day with the dogs for the colony's
  handler at the musher's side (Animals); a hot meal carried out (goodwill).
- **R8E-C2. A fisher from the coast** (the coast; the sea's fish of the player's mods): the catch, thirty fish, set down by the
  gate for silver; a day making nets and traps with the colony's crafter (Crafting).
- **R8E-C3. A prospector** (hills or mountains; a seam of ore the colony can see and hasn't marked): for silver the seam (up to
  fourteen cells of it) is marked for the miners and A walks out to it; or a day at the rock face with A (Mining).

## Small troubles of visitors (R8E-N1, R8E-N2)

`Defs/EncounterDefs/Rimfolk_Round8_Visitors_Troubles.xml`, checks in `Round8Events.cs`. Read from the map in the morning, each
costing 5% of the rest bar as its lines tell, with a short bad mood; the Almanac's page of the home's nuisances names both.

- **R8E-N1. Guests up late**: a visitor of a people at peace (never a prisoner or a slave) stands within eight cells of the
  bed someone slept in. Fixed by giving guests a place to sleep away from the bedrooms.
- **R8E-N2. The camp up late**: a camp of strangers on the colony's land has its fire within twenty-six cells of the bed.
  Fixed by the camp moving on.

## Encounters (R8E-X1 to R8E-X3)

`Defs/EncounterDefs/Rimfolk_Round8_Away_Encounters.xml`. A visitor and one of the colony's grown people.

- **R8E-X1. Dew at first light** (the desert, the morning): how their people catch the dew (Plants 250, a mood).
- **R8E-X2. A net against the night** (the jungle or the marsh, the evening or night): how their people keep the insects off
  at night (Crafting 200, a mood).
- **R8E-X3. The stars they steer by** (a clear night, outside): A goes over to the visitor and they stand under the sky for
  an hour (a visit); Intellectual 250, a mood each.

## Missions (R8E-M1, R8E-M2)

`Defs/MissionDefs/Rimfolk_Round8_Away_Missions.xml`. Both of the cold months.

- **R8E-M1. Hands for the ice harvest** (`MissionHands`, kind `icecut`; winter, below -2 °C outside): two of the colony's
  builders (Construction 4 or more) by caravan to a friendly town for a day and a half on the frozen lake; pay, a gift, what
  they learned and the town's memory of who came; half the stay earns half.
- **R8E-M2. Fuel for their winter** (`MissionDelivery`, kind `winterfuel`; autumn and winter): firewood for a tribe or a
  village (150 to 300 logs), chemfuel for an industrial colony, chemfuel and components for a spacer one; collected at the gate
  by their carts, paid at half again its worth.

## Files

- New: `Defs/IncidentDefs/Rimfolk_Round8_Events.xml`, `Defs/IncidentDefs/Rimfolk_Round8_Visitors_Callers.xml`,
  `Defs/EncounterDefs/Rimfolk_Round8_Visitors_Troubles.xml`, `Defs/EncounterDefs/Rimfolk_Round8_Away_Encounters.xml`,
  `Defs/MissionDefs/Rimfolk_Round8_Away_Missions.xml`, `Defs/ThoughtDefs/Rimfolk_Round8_Events_Thoughts.xml`,
  `Languages/English/Keyed/Rimfolk_Round8_Events.xml`, `Source/ColonyCouncil/Happenings/Round8Events.cs`,
  `Source/ColonyCouncil/Happenings/Round8EventsMath.cs`, `Tools/Tests/Round8EventsTests.cs`, this page.
- Shared, one entry each: `Tools/Tests/Tests.csproj` (the math linked), `Tools/Tests/Program.cs` (the test registered),
  `Tools/Tests/NeighboursFourTests.cs` (the two missions among those that share the missions' one draw, as round 5's are),
  `Tools/playout_audit.py` (the round's five effects known as play-outs), `Defs/AlmanacArticleDefs/Almanac_Council.xml` (the
  two troubles in the paragraph on the home's nuisances).

## Not tried in the game

Nothing of the round has run in the game. Worth watching: whether the harvest party at 19 to 23 o'clock finds people awake
before their bedtime; how often the climate draws a snowless winter or a warm spring on the player's land (the two events wait
for it); that the search along the water finds the colony's water on a coast map; that wild grazers come to the hay set down
in front of them; the prospector's seam on a map with ore in sight; how far a visitor's chosen place sits from the bedrooms
(the guests' trouble reads only the distance, not walls between).

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

None of the eighteen needs a mod the player hasn't enabled: they use the game's and the active mods' own things. Of the
subscribed mods that are off:

- **Medieval Total Rim: Animals** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; catalogued for 1.6 and
  1.7): the Pyrenean mountain dog and the hounds would let the musher offer more than the game's husky, and its horses, sheep
  and cattle breeds are more game for a year of plenty and more grazers for the hard winter.
- **Medieval Overhaul Deep Vein Mining** (2942453140) would give the prospector deeper seams, but it needs Medieval Overhaul,
  which is catalogued only up to 1.6, not the 1.7 the player plays.
