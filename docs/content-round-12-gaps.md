# Content round 12, the gaps: ten council questions and eight events (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going until
i have no tokens", and earlier: more content in the existing categories, "except maybe decrees, since too many makes it
confusing". The second review of the council's questions and the events (0.379.0, `docs/review-events-council-2.md`, written by
`Tools/event_coverage.py`) counted every question and event and named the gaps. This part (prefix R12G) fills them inside the
frames that exist: `DilemmaDef`s with a worker each, and events told from data (`HappeningWorker_Setting`, through
`HappeningWorker_R12G`). No new system, window, setting, saved collection or `Sched` offset; no decree and no happening of the
gods.

## The gaps, before and after

Counted by `python3 Tools/event_coverage.py` before the round and after it.

| | Before | After |
|---|---|---|
| Council's questions by subject | neighbours 3, drink 2, prisoners 6, children 8 | neighbours 5, drink 5, prisoners 8, children 11 |
| Council's questions in winter | 13 | 17 |
| Council's lines for a land | forest 2, grassland 2, hills 2, river 3; lake, oasis, valley, canyon, island, caves, cliffs, crater 0 | forest 6, grassland 6, hills 7, river 7; lake 2, oasis 2, valley 5, canyon 2, island 2, caves 1, cliffs 2, crater 2 |
| Events by subject | faith 3, council 7, prisoners 8, drink 3 | faith 5, council 9, prisoners 9, drink 5 |
| Events in winter | 17 | 21 (weather now 10 of 21 there) |
| Events' lines for a land | lake, oasis, valley, canyon, island, caves, cliffs, crater 0 | lake 1, oasis 2, valley 2, canyon 2, island 2, caves 2, cliffs 2, crater 2 |

Geological Landforms is active in the player's list (`docs/player-mods/mods.tsv`, `m00nl1ght.geologicallandforms`, load order
69), and the game's Odyssey has its own lakes, valleys, chasms and caves; `Lands` reads both. So every one of the eight lands has
lines now. The subject is the coverage tool's own rough sort (a word count over the name, the openings and the answers): each
item was written to count where its gap is, and the table is what the tool says.

## The rules on every item

- **Trade-offs the game keeps.** `python3 Tools/impact_audit.py --filter R12G`: events 24 answers, none flavour-only, thin, empty
  or promising more than they do; council 30 answers, the six flavour-only and the four empty are the plain refusals.
  `dilemma_balance`'s measure finds one answer dominated, the refusal of the first hunt.
- **Moods small and short.** Sixteen memories, all of one point for one or two days; two good ones (lessons at the table, the
  first hunt).
- **Plays out on the map, nobody held.** Prisoners' orders (the warden's own work), bills at the colony's benches, blueprints
  for the builders (a school desk, the barrels moved, a fire, lamps), zones (a field, a shelf for the drugs), the game's own
  allowed area and medical care, the colony's drug policies, their people's couriers at the gate (goods sold or given, a pair of
  animals led away, wood traded for grain), and play-outs of the frame (a visit to the cell, lessons, a hunt, a toast, a
  sermon, a meal carried out, a walk to the gate, a work party). Every walk goes through the play-out frame, never to one
  drafted, in a break, down or on the player's order.
- **Waits out a fight.** Every item is in the council's schedule or the storyteller's draw, which wait until a fight at the
  colony is over (`DilemmaWorker.ComesInAFight` is false for all ten). A question about someone gone falls away by the frame
  (`DilemmaGoneMath`); the prisoner's answers check that the prisoner is still the colony's.
- **Shared waits.** The brewer's crop and beer or bread share the group `brewing`; the youngest's first hunt joins the group
  `hunt` with the autumn hunt and the lean hunt. `python3 Tools/event_coverage.py --check` passes: no near-duplicate unanswered,
  no trigger that can never be true, an opening for every age.
- **Prisoners** only by the game's own prisoner mechanics: the warden's orders (recruit, Ideology's conversion), their
  resistance, the game's release, their medical care. Nothing enslaves, executes or harvests; the round never sets those orders.
- **Children** only learn (a lesson, a school desk of their own) or are kept to the home ground by the game's allowed area;
  nothing asks work of them. The youngest's first hunt is for grown colonists of 13 to 17, adults to the game.
- **Harm.** Nothing here hurts anyone by its own doing. The two hunts are the game's own hunting: a hunted animal may turn as in
  any hunt, named under the answer (`Harm/HuntsBite.cs`, the shared budget). A sick prisoner kept on herbs is tended as the game
  tends with that care. Beer left in the cold spoils by the game's own barrel.
- **Every age.** Every opening has the tribal, medieval, industrial and spacer forms and one for any colony, and every item has
  lines for three lands or more (events two or more). Lamps, warmers and desks are the colony's own age: a torch or a campfire
  without power or the learning, a standing lamp or a heater with them.
- **Text.** The council's questions in the flavour style (as before the plain pass); event cards, messages and the interface in
  plain words. No god named, nothing by kin, no countdown, no em dash or exclamation mark.
- **Quiet Wonders' effects** where something shows, the game's own when it returns nothing: seed puffs on the new fields, build
  dust where a desk or a fire is marked, a glint at the new lamps, snow puffs over the cold barrels, snow bokeh at the dark door.
- **The full mod pool**, by what a thing is: any brewing bench's recipe whose product ferments into drink (the game's wort,
  Rim-Bees' must, Vanilla Brewing Expanded's mushes) or is a drink, and its crop; any alcohol of any mod for the drink in the
  stores; any social drug for the faith that forbids them; any of the game's or a mod's fermenting barrels of the game's class;
  any herd animal but a Pokémon, a sacred or a bonded one. `python3 Tools/poolcheck.py` is OK.

---

## Ten council questions (R12G-C1 to R12G-C10)

`Defs/DilemmaDefs/Rimfolk_Round12_CouncilGaps.xml` (with their memories), `Source/ColonyCouncil/Dilemmas/DilemmaWorkers_Round12Gaps.cs`
(`R12GContext`, `R12GCouncil`, the workers `DilemmaWorker_R12G*` and the effects). The third answer of each is the plain refusal,
the default.

| | Gaps | Asked when (and how often it holds) | Answers, on the map |
|---|---|---|---|
| C1 a prisoner through a lean winter | prisoners, winter; the hills, valley, northern forest, tundra | winter, a prisoner in the cell, and the stores feed every mouth (the prisoner's too) for under 30 days. Every winter the colony holds a prisoner on land with four seasons; the player's save at day 25 holds about nine days' food for its five people, so short stores are the common case early on | let them go before the snow deepens (the game's release); or the warden wins them over: resistance -6, the warden's orders set to recruit, an evening's visit at the cell, Social for the warden; or keep them as before |
| C2 the brewer's crop | drink, neighbours; the river, grassland, valley, oasis | the stores hold the brewer's crop (the game's hops, any mod's) for two batches and 30 at least, a bench brews it, a people at peace with a town. After each hops harvest in a colony that brews (a plant gives about 8); none on the player's map now (no brewery) | as many batches as the crop makes (up to four) ordered at the bench, first in line (Cooking); or sold to their people at its worth and 15% more, their courier collects it, goodwill +3 (Social); or left in the stores |
| C3 the children's winter lessons | children, winter; the crater, caves, mountains, forest | winter, a child at home (Biotech), and a grown-up with Intellectual 5 or more. Every winter in a colony with children; none in the player's save yet | the scholar teaches the child at the table in the evening (a lesson in Intellectual); or a school desk (Biotech's own) marked in the dining or rec room for the builders, where the colony's teachers give the game's own lessons; or let them play until spring |
| C4 firewood for the neighbours | neighbours, winter; the forest, northern forest, hills, canyon | winter, a people at peace with a town, and 300 logs or more in the stores. Most winters in a colony that heats and cooks with wood | 150 logs given (their courier, goodwill +8, Social); or the logs for their grain (they bring corn, rice or potatoes worth the wood and take the logs, goodwill +2); or the colony keeps its wood |
| C5 beer for the long nights | drink, winter; the lake, island, cliffs, coast | winter, eight or more measures of alcohol in the stores (any mod's), a people at peace. A brewing colony's winter, or one that bought or took beer | an evening's toast for the colony, a cup poured from the stores for each who comes; or a cask of six sent to their people (goodwill by its worth, 3 to 10); or kept in the stores |
| C6 the prisoner in the cell | prisoners; the jungle, marsh, lake, oasis, river | a prisoner ill or wounded and wanting the doctor (a disease, an infection, wounds to tend), and the colony's medicine scarce (1 to 15 doses). Most prisoners are taken wounded after a raid; the player's save holds four doses of medicine | the best medicine for them (the game's own care setting), resistance -2, Medicine for the doctor; or herbs and bandages only (herbal or less where the stores hold herbs, else none), the best kept for the colony; or left to the doctor |
| C7 the children out in the wild | children; the forest, grassland, jungle, canyon, cliffs | out of winter, a child with no allowed area seen 30 cells or more from the colony's middle, outside the home ground and the roofs. When a child goes off on the game's own walks | the children kept to the home ground (their allowed area set to the home area); or the grown-up who knows the land takes the child out for a lesson in plants or animals; or let them roam |
| C8 the youngest's first hunt | children (the youngest grown), the land; the hills, grassland, forest, valley | a grown colonist of 13 to 17 carrying a ranged weapon, Shooting 5 or less, a hunter four levels ahead who hunts, wild game of some size on the land. Biotech colonies with teenagers, and any colony with a young hunter | the youngest goes out with the hunting party (the game's own hunt, a hunted animal may turn; Shooting); or a longer lesson at home from the hunter (more Shooting, no hunt); or not yet |
| C9 the neighbours ask for a pair | neighbours; the grassland, hills, valley, river | out of winter, six or more grown animals of one kind (not bonded, not anyone's, never a Pokémon or a sacred one), a people at peace with a town, goods coming and going on. A colony with a herd | a pair (a male and a female where there are both) sold: their courier brings the price and leads them away; or given: goodwill 4 to 12 by their worth; or kept |
| C10 beer or bread | drink, fields; the hills, valley, river, island, crater | out of winter, the colony brews at a bench but grows none of its crop, and eight or more open cells lie beside its fields. After the colony builds a brewery | a field of up to 20 cells for the brewer's crop and a sowing party; or the same ground for the colony's main crop; or left unsown |

## Eight events on the map (R12G-E1 to R12G-E8)

`Defs/IncidentDefs/Rimfolk_Round12_EventsGaps.xml`; worker `HappeningWorker_R12G`, readings `R12GEvents` and the effects in
`Source/ColonyCouncil/Happenings/Round12GapsEvents.cs`; rules in `R12GMath` (`Happenings/Round12GapsMath.cs`).

| | Gaps | When (and how often it holds) | Answers, on the map |
|---|---|---|---|
| E1 a rule on drink | drink, council; the river, valley | one of the colony's grown people drunk (the game's alcohol at tipsy or past it) or with a hangover. After a binge, a party with drink, or two cups in an evening | a rule: no drink for pleasure in the drug policies of the colony's grown people (a habit already formed is still fed, a schedule left); or the drunk one makes up for it with a day's cleaning and hauling (a work party of one); or let it pass |
| E2 beer in the cold | drink, winter; the caves, cliffs, tundra, northern forest | fall or winter, a fermenting barrel of the game's kind with beer working in it, colder than 4 C. On the game's kind of weather (the season's mean, the sun's swing, a few days' drift; 400 years a land): a barrel in the open is that cold on 82% of temperate fall days and every temperate winter day; in an unheated room on 34% of temperate fall days and 91% of temperate winter days (24% in a warm temperate winter, every day in the cool and the cold) | the barrels moved into a warm room (a storeroom, workshop or kitchen, 7 C or more) by the game's own reinstalling, the beer in them kept; or a fire marked in their room (a heater with power and the learning, else a campfire; not for barrels in the open); or leave them |
| E3 prayers behind the bars | faith, prisoners; the crater, oasis | Ideology, a prisoner of another faith than the colony's who could still be won (recruitable, some resistance left). Nearly every prisoner, since raiders keep their own people's faith | the warden set to bring them to the colony's faith (Ideology's own conversion), and the colony's moral guide (else its best talker of the faith) visits the cell; or their faith left alone: resistance -3 and the warden set to recruit; or as before |
| E4 the council's winter rule | council, winter; the valley, island, mountains | winter, the stores feed the colony for under 25 days, and orders for fine or lavish meals stand at its stoves. Colonies past the simple meal in a lean winter | the orders for finer meals paused until the player resumes them (plain meals only); or a hunting party of two after game for the stores (the game's own hunt); or carry on |
| E5 a priest on the winter road | faith, winter; the canyon, hills, forest | winter, a priest of a people of the colony's own age at the gate, and a table or a fire at the colony. Every winter, as other callers come | a sermon at the fire or the table with the priest speaking (a gathering), goodwill +3; or a hot meal carried out and a night by the gate, goodwill +4; or sent on |
| E6 the warden's word | prisoners, council; the island, canyon | a prisoner who could join, their resistance worn to 1 or less, and the warden not already asking (nor releasing or the like). When the warden has worn a prisoner down on the game's own reduce-resistance order | the warden set to recruit (Social); or let them go home (the game's release); or as before |
| E7 a dark door in the long nights | winter; the lake, cliffs, caves, crater | winter, 16 to 21 o'clock, an outer door of the colony's in its home ground with no light of its own within five cells, and a lamp the colony can build. The player's map has 37 doors and one torch lamp: most winter evenings on four-season land | up to three lamps marked by the dark doors (a standing lamp with power and the learning, else a torch); or the one on watch walks to the gate at dusk; or leave it |
| E8 beer and drugs in the stores | drink, faith; the oasis, coast | Ideology, a colonist whose faith forbids drugs or keeps them to medicine, and five or more social drugs in the stores. Several faiths in the player's world forbid drugs (the precept stands seven times in the save); looted and bought beer and smokeleaf are common | sold to a people at peace (up to 40 of the most plentiful, their courier brings the silver); or a store of up to six cells of their own, in a storeroom or workshop or beside the old store, that takes only drugs, first in line; or as before |

## Measured

- `python3 Tools/event_coverage.py --check`: passes; the counts above.
- `python3 Tools/impact_audit.py --filter R12G`: no answer flavour-only, thin, empty or promising more than it does but the
  plain refusals.
- `python3 Tools/playout_audit.py`: no candidates of the round (its effects in its list, four answers read and skipped:
  two refusals and the drink rule, a policy with nothing to walk to; `Tools/playout_skips.txt`).
- Def validator 0 errors; labelcheck, poolcheck, interaction audit, save estimate (`--strict`), almanaccheck all clean; nothing
  the DLL uses changed in 1.7.
- The triggers: from the player's save (`Eastern Menistan.rws`, read as text with Python: day 25 of a hot jungle with a river,
  five colonists, about 75 nutrition in the stores, four doses of medicine, 37 doors and one torch lamp, no prisoner, child,
  brewery or herd yet) and, for the barrels in the cold, the game's own kind of daily temperature over 400 years on five lands
  (`scratchpad/r12g/coldsim.py`, kept with the session). The player's jungle has no winter, so the winter pieces come on land
  with four seasons.

## Files

New: `Defs/DilemmaDefs/Rimfolk_Round12_CouncilGaps.xml`, `Defs/IncidentDefs/Rimfolk_Round12_EventsGaps.xml`,
`Languages/English/Keyed/Rimfolk_Round12_Gaps.xml` (`CC_R12G_*`), `Source/ColonyCouncil/Dilemmas/DilemmaWorkers_Round12Gaps.cs`,
`Source/ColonyCouncil/Happenings/Round12GapsEvents.cs`, `Source/ColonyCouncil/Happenings/Round12GapsMath.cs`,
`Tools/Tests/Round12GapsTests.cs`, this page.

Shared, appended: `Tools/Tests/Tests.csproj` (the math linked), `Tools/Tests/Program.cs` (the test registered),
`Tools/playout_audit.py` (the round's effects), `Tools/playout_skips.txt` (four answers).

## Not tried in the game

Nothing of the round has run in the game; the build, the def validator, the tests and the audits pass. Worth watching:

- The barrels reinstalled with their beer in them (the game keeps a building's own fields through its minifying), and the
  warm room's cells.
- The drink rule: no drink for pleasure in the policies of the colony's grown people, an addict still fed; the toasts then pour
  only for those whose policy allows it.
- Ideology's conversion order set with the colony's faith on a prisoner, beside the recruit order.
- The school desk's place in the dining or rec room, and the game's lessons at it.
- The children's allowed area set to the home area, and children going about their play inside it.
- A pair of animals led away by a people's courier, the price set down with the first.
- The priest's sermon with the visitor as the speaker, and the night by the gate.
- Lamps marked a step or two out from the dark doors, off the doorway.
- The drugs' own store taking the drugs from the others (first in line), and the brewer's bill at a Vanilla Brewing Expanded
  still.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

None of the eighteen needs a mod the player hasn't enabled. Of the subscribed mods that are off:

- **Tavern** (https://steamcommunity.com/sharedfiles/filedetails/?id=3775694305; 1.6 and 1.7): tavern furniture and food for
  the evenings with drink. Rimfolk's toast would use its rooms once on; nothing of it is named, so nothing is needed.
- **[1001] Electric Braziers** (https://steamcommunity.com/sharedfiles/filedetails/?id=2880247055; 1.4 to 1.7): braziers that
  light without fuel, for the dark doors. The lamps are the game's torch and standing lamp by name, so Rimfolk would need a line
  to pick a brazier there.
