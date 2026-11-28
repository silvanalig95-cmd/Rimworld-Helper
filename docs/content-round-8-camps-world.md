# Content round 8, camps and world events: five camps and six world events (28 November 2026)

The player asked: "add more content in the categories you listed ... except maybe decrees, since too many makes it
confusing", and then: "content round then please". This part is the camps and the world events (prefix R8C), built
alongside three other parts of the round. Everything here is content inside the frames that exist: camp kinds
(`CampKindDef`, a `CampWorker` for the ways of its own, its state a few values in a `CampWorkState` saved with the camp) and
world events (`WorldSituationDef` with a `SituationWorker_Variety`). No new system, window, setting, saved collection or
`Sched` offset, and no decree.

## What there was: the counts, and the gaps chosen

Counted from the defs before this round (`Defs/CampDefs/`, `Defs/WorldSituationDefs/`):

| | Before | After |
|---|---|---|
| Camp kinds | 100 | 105 |
| Camps tied to jungle land | 0 | 1 (mahouts) |
| Camps tied to desert land or the dry years | 0 (the fire-watchers come to dry grass in summer) | 1 (well-diggers) |
| Camps tied to the sea's shore | 0 (the fishers need any water with fish) | 1 (beach-seiners) |
| Winter folk (`winter`) | 8 | 9 (snow crew) |
| Camps that read the land's own climate (`LandClimate`: season character, year extreme) | 0 | 2 (well-diggers, snow crew) |
| Camps by season (any / spring / summer / fall / winter / permanent summer / permanent winter) | 85 / 8 / 7 / 8 / 5 / 1 / 4 | 87 / 11 / 9 / 11 / 6 / 3 / 5 |
| Camps in their people's form for tribal / medieval / industrial / spacer | 35 / 32 / 32 / 23 | 40 / 37 / 37 / 28 |
| World events | 107 | 113 |
| World events tied to the coast | 0 | 1 (a whale on the shore) |
| World events tied to the desert | 0 | 1 (the dust road) |
| World events tied to the jungle | 0 | 1 (the forest in fruit) |
| World events tied to the cold (the colony's land below freezing) | 2 (the hard winter, the ice road) | 3 (the cold hearths) |
| World events by season (any / spring / summer / fall / winter / permanent summer / permanent winter) | 87 / 17 / 13 / 16 / 3 / 10 / 3 | 91 / 18 / 14 / 16 / 4 / 10 / 4 |
| World events in all four of their people's ages | 22 | 28 |
| Follow-ups of the region's drought / hard winter (both started by the land's own climate in a drought year or a hard winter, `LandClimate.RegionFollows`) | 1 / 1 | 2 / 2 |
| World event kinds | 73 | 79 |

So the thinnest gaps were the lands (no camp or world event of the jungle, the desert or the sea's shore), winter among the
world events, the spacer and the later ages among the camps, and anything that follows the land's new climate. Every item
below fills one or more of them; each comes in all four ages of its people.

## The rules on every item

- **Every age.** Each camp's titles and letters take its people's age (`[their:tribal]`...), each world event's names and
  letters its people's (`[theirTribal]`...). Where a thing given depends on means, it takes the colony's and the people's:
  the whale's share is salted meat in the old ages and rendered oil (chemfuel) where both are past them; the well is Dubs
  Bad Hygiene's primitive well only where the colony could build it, else a water hole.
- **The gods are unseen.** No god is named anywhere in the eleven, and no faith speaks.
- **The colony is the family.** Nothing reads kin, houses or lines.
- **Harm:** none of the eleven hurts anyone by itself. Taking the old people of the cold hearths in for two nights carries
  the frame's own small risk of a quarrel after supper that any guests' night indoors has (`Harm/Quarrels.cs`, the shared
  budget), named on the answer. The forest's animals that come to feed are grazers, never a hunter of them.
- **Answers play out on the map**, with no countdown in the words; what the words say happens is what the player sees.
  Bubbles are one sentence, said through the camps' `SayMoment`.
- **Text:** camps and world events keep their flavour style (CLAUDE.md, 20 November 2026); messages, the answers' impact
  lines and the Almanac are plain.
- **Mods:** only `active` rows of `docs/player-mods/`, softly (`MayRequire` in the defs, by name in code), the game's own
  after.
- **Saved state:** each camp's state is a few values and single references in its `CampWorkState`; each world event's in
  its own flags and numbers. No new saved collection.

---

## Camps (R8C-C1 to R8C-C5)

`Defs/CampDefs/Rimfolk_Round8_Camps.xml`, `Source/ColonyCouncil/Camps/CampRound8.cs` (workers `CampWorker_R8C*`, effects
`DilemmaEffect_R8C*`, states `R8C*State`).

**R8C-C1. Mahouts** (`Rimfolk_Camp_Mahouts`, `CampWorker_R8CMahouts`; the jungle)
- **When:** on jungle land, or land whose own wild animals include an elephant, where their elephant can live in the season,
  with grown trees on the land; more often while the region rebuilds.
- **On the map:** two to four keepers with their working elephant (Vanilla Animals Expanded's Indian elephant, else the
  game's). By day one of them works it by their picket, or leads it down to water near their camp and bathes it, the
  elephant standing for it. They fell a tree now and then for their own fire.
- **Answers (their page):** hire them to fell timber (a few of them fell grown trees near their camp, about sixty logs, left
  by the stumps for the colony's haulers: the frame's own felling); learn how they handle the elephant (a lesson, animals).
- **Every age:** forest elephant keepers with a goad (tribal), mahouts under contract to the sawyers (medieval), a logging
  company's elephant team (industrial), keepers of a work elephant bred back from an old gene bank (spacer).
- Not a duplicate of the woodcutters (logs, no beast), the beast show or the beast-catchers.

**R8C-C2. Well-diggers** (`Rimfolk_Camp_WellDiggers`, `CampWorker_R8CWellDiggers`; the desert and the dry years)
- **When:** on desert land, in a dry season or a drought year of the land's own climate, or while the region's drought runs
  (four times as often then); never while it rains.
- **On the map:** their diviner walks the ground round their camp with a rod or a forked stick; one of them digs a trial pit
  by their fire (dirt thrown up as they dig).
- **Answers:** have them dig the colony a well (silver): two of them dig at the edge of the colony's ground nearest their
  camp, on natural open ground out of the home area, a spell at a time over the working hours; after six spells the well
  stands: Dubs Bad Hygiene's primitive well where it is on, its research done and it can be placed there, else a water hole
  of two cells of shallow water (a splash as it fills). Half dug or more when they leave: they finish it first. Never
  started before they go: the silver is carried back to the gate. Learn how they read the ground (a lesson, mining).
- **Every age:** water-finders with a forked branch (tribal), a well-digger with a windlass and a diviner's hazel rod
  (medieval), a boring crew with an auger and brass rods (industrial), a water survey team with a ground scanner (spacer).
- Not a duplicate of the herders by the water, the fouled wells or the town's well run dry (a storyline: water carted in).

**R8C-C3. Snow crew** (`Rimfolk_Camp_SnowCrew`, `CampWorker_R8CSnowCrew`; the snowy winters)
- **When:** fall to spring, with deep snow lying near the colony and the air below freezing; less snow brings them in a
  snowy or a hard cold season of the land's own climate, and they come more often while the region has a hard winter.
  Winter folk, in the winter folk's clothes.
- **On the map:** by day they clear the snow from their own ground round their fire (the game's own snow clearing).
- **Answers:** have them clear the colony's paths (silver): two or three of them clear the snow from the colony's open
  ground over the working hours, by its doors first, then the yard nearest the middle, up to a hundred and fifty cells;
  never under a roof, never a field. Never started before they go: the silver back. Learn how they bank the snow into a
  windbreak (a lesson, construction).
- **Every age:** shovellers of bone and wood (tribal), a town's snow gang with a grit sledge (medieval), a county road crew
  with a hand plough (industrial), a clearance team with heated shovels (spacer).
- Not a duplicate of the snow-carvers (figures), snow on the roof (an event) or the colony's own snow-clearing area.

**R8C-C4. Beach-seiners** (`Rimfolk_Camp_Seiners`, `CampWorker_R8CSeiners`; the sea's shore)
- **When:** spring to fall, on the coast, where the sea's shallows near the shore hold fish (Odyssey's fish stock; with
  only Vanilla Fishing Expanded, any).
- **On the map:** a family with a long net and a dog; by day two of them wade into the shallows with it, and each evening
  they haul it in: twelve to twenty-four of the sea's own fish (the game's catch at that water, its stock going down by it;
  the fishing mod's where Odyssey is off) into their store, with a splash in the water (Quiet Wonders' where it is on).
- **Answers:** send people to help haul the net this evening (a gathering at their camp in the evening; that haul waits for
  them, is half again as big, and half of it is set out at the edge of their camp for the colony); buy a basket of their
  catch (twenty, set out at the edge of their camp); learn to work a net (a lesson, animals, which fishing uses).
- **Every age:** net-haulers with gourd floats (tribal), a seining family with a hemp net and a cart (medieval), a beach-net
  crew with a nylon seine and salt barrels (industrial), a shore-net crew with a float drone (spacer).
- Not a duplicate of the fishers (any water, a catch of their own), what the storm threw up (an event) or the run.

**R8C-C5. Horse-breakers** (`Rimfolk_Camp_Breakers`, `CampWorker_R8CBreakers`; any land, every age)
- **When:** spring to fall, only while the colony has an animal that walks free (not one kept in a pen) with something
  left to learn; more often with a great herd or a fair in the region.
- **On the map:** two or three breakers with a few beasts of their own (horses, Vanilla Animals Expanded's zebra, donkeys);
  by day one of them works one of their beasts on a line at the edge of their camp, the beast standing for it.
- **Answers:** have them school one of the colony's animals (silver): the least taught that walks free is led over to their
  camp, one of them works it there for two hours (led back if it strays), and it comes away a step further in the next of
  the game's own lessons it can take (obedience first), two steps from a breaker with Animals 10 or more; it walks home
  after. Never brought, or never kept with them long enough: the silver back. Learn how they school a beast (a lesson,
  animals).
- **Every age:** beast-tamers with rawhide ropes (tribal), horse-breakers with lunge lines (medieval), travelling animal
  trainers with whistles (industrial), animal behaviourists with a slate of notes (spacer).
- Not a duplicate of the dog-breeders (dogs sold), the travelling trainers (Pokémon) or the beast show.

---

## World events (R8C-W1 to R8C-W6)

`Defs/WorldSituationDefs/Rimfolk_Round8_World.xml`, `Source/ColonyCouncil/World/Variety/WorldRound8.cs` (workers
`SituationWorker_R8C*`, effects `WorldEffect_R8C*`), pure rules in `World/Variety/Round8CampsWorldMath.cs` (`R8CMath`).

**R8C-W1. A whale on the shore** (`Rimfolk_WS_Whale`; kind `whale`; the sea)
- **In the region:** only for a colony on the coast. A whale has stranded near a friendly people's town, and all of them
  are at it with knives.
- **On the map:** their runner at the gate; later their carriers pass the colony on the road with the meat and oil.
- **Answers:** buy a share (paid at the gate, carried up by their people: sixty salted meat in the old ages, or forty
  chemfuel where the colony and the people are both past them, at about two thirds of its worth); send the colony's cook to
  help cut it up (the far errand, two days; home with cooking learned and half a share); not now.
- **Endings:** nothing wasted; the sea takes back what was left.
- **Every age:** the great fish cut with flint knives (tribal), the town's custom of what the sea gives (medieval), the
  town's flensers and winches (industrial), a salvage crew with powered blades (spacer).

**R8C-W2. The dust road** (`Rimfolk_WS_DustRoad`; kind `dustroad`; the desert)
- **In the region:** only for a colony on desert land. Dust storms have buried a friendly people's road.
- **On the map:** travellers caught by the dust come to the gate; later a road-keeper.
- **Answers:** shelter the travellers by the colony's wall for the night and sell them a meal each (meals carried out and
  eaten, their silver paid); shelter and feed them for nothing; send them on. Then: send the colony's strongest to dig the
  road clear (the far errand, two days, for a wage, construction learned); forty logs for their sand-fences; nobody spared.
- **Endings:** the road open again (with the colony's help: the first traders through come by the colony's gate, the game's
  own caravan); the road stays closed until the rains.
- **Every age:** the trail's waymarks dug clear with baskets (tribal), road-keepers with shovels and sand-fences (medieval),
  the highway's road crews (industrial), the transit line dug clear by hand (spacer).

**R8C-W3. Seed corn** (`Rimfolk_WS_SeedCorn`; kind `seedcorn`; after the drought)
- **In the region:** after the region's drought, which the land's own climate starts in a drought year, a friendly people
  ate its seed grain.
- **On the map:** their headman at the gate; if the colony lends seed, their sowers pass on the road with it.
- **Answers:** lend them seed (forty to seventy of the colony's raw food by its wealth, carried out; its worth owed back in
  silver when the event ends); send the colony's best grower to show them a crop that stands the dry (the far errand, three
  days, plants learned); none to spare.
- **Endings:** a harvest (they pay what they owe and fifty silver of the harvest besides); a thin year (they pay what they
  owe and no more).
- **Every age:** empty seed baskets (tribal), the town's seed-corn (medieval), a seed appeal (industrial), the seed vault
  eaten from (spacer).

**R8C-W4. The herds lost to the winter** (`Rimfolk_WS_WinterKill`; kind `winterkill`; after the hard winter)
- **In the region:** in the spring or summer after the region's hard winter (which a hard cold winter of the land's own
  climate starts), a friendly people's herders lost most of their stock.
- **On the map:** their herders at the gate with empty halters.
- **Answers:** sell them a pair of the colony's farm animals (of a kind it keeps three or more of, grown, never a bonded
  one, and only animals that walk free, as one shut in a pen can't walk out to the gate: they walk out to the herders,
  become theirs and go home with their group; the herders pay a fifth over their worth where they stand; offered only when
  the colony has such a pair); sixty hay for the beasts they have left; the colony keeps its own.
- **Endings:** the herds grow again; slow to come back.
- **Every age:** the empty grazing (tribal), the winter-kill (medieval), the ranches' stock losses (industrial), the herd
  shelters that lost power (spacer).

**R8C-W5. The cold hearths** (`Rimfolk_WS_ColdHearths`; kind `hearths`; the winter)
- **In the region:** in winter, while the colony's own land is below freezing, a friendly people's town has no fire.
- **On the map:** their runner at the gate; a few of their old people and a child at the gate.
- **Answers:** sixty logs for their fires; send the colony's best builder to help put it right (the far errand, two days,
  construction learned); the colony needs its wood. Then: take the old in for two nights (a corner indoors, with the
  frame's own small risk of a quarrel after supper named as for any guests' night indoors); a hot meal each before they go
  back; send them on.
- **Endings:** fires lit again; no fire until the thaw.
- **Every age:** the peat and dung stores flooded and frozen (tribal), the woodyard burned (medieval), the coal train snowed
  in (industrial), the heating plant down (spacer).

**R8C-W6. The forest in fruit** (`Rimfolk_WS_Fruiting`; kind `fruiting`; the jungle)
- **In the region:** only for a colony on jungle land. The forest fruits all at once, as it does every few years.
- **On the map:** four to seven of the forest's animals walk in from the edge to feed (the game's monkeys and capybaras,
  Odyssey's macaws, Vanilla Animals Expanded's tapirs, each where it can live now; else the land's own grazers): wild,
  peaceful, the colony's to hunt or tame. Then a gatherer at the gate.
- **Answers:** buy sixty of their fruit and berries (the game's berries, set down at the gate); send the colony's grower to
  pick with them (the far errand, two days, plants learned, forty home with them); not now.
- **Endings:** brought in and dried; much of it rotted in early rains.
- **Every age:** the fruit moon (tribal), the forest's bounty (medieval), the canneries working through the night
  (industrial), a survey team recording the forest's mast (spacer).

---

## Files

New: `Defs/CampDefs/Rimfolk_Round8_Camps.xml`, `Defs/WorldSituationDefs/Rimfolk_Round8_World.xml`,
`Languages/English/Keyed/Rimfolk_Round8_CampsWorld.xml` (`CC_R8C_*`), `Source/ColonyCouncil/Camps/CampRound8.cs`,
`Source/ColonyCouncil/World/Variety/WorldRound8.cs`, `Source/ColonyCouncil/World/Variety/Round8CampsWorldMath.cs`,
`Tools/Tests/Round8CampsWorldTests.cs`, this file.

Shared, each a few lines added: `Source/ColonyCouncil/Text/Facts/FactsMath.cs` (the five camps' facts tags),
`Tools/Tests/Program.cs` (the test registered), `Tools/Tests/Tests.csproj` (the math linked),
`Tools/Tests/CampWordsSaidTests.cs` (the five workers' moments), `Tools/Tests/FarErrandTests.cs` (the five answers that
send a colonist to a far town), `Tools/world_impact_audit.py` (the round's effects in its
table), `Defs/AlmanacArticleDefs/Almanac_Camps.xml` and `Almanac_WorldSituations.xml` (a section each; no keyword changed).

Dev actions: "Round 8: one of the new camps here now..." and "Round 8: start one of the new world events now...".

## What was not tried in the game

None of it has run in the game; every static check and test passes. Worth watching:

- The well: whether Dubs Bad Hygiene's `PrimitiveWell` spawned outright as the colony's works with its water grid, and
  whether `GenConstruct.CanPlaceBlueprintAt` accepts it on the chosen ground; the water hole's two cells next to the
  living land's still-water rules (`LandWater`), which may draw it back in a dry spell like any pond.
- The snow crew's `ClearSnow` jobs given to another people's pawns inside the colony's home area, and their camp's duty
  letting them finish the queue.
- The seiners' haul: `FishingUtility.GetCatchesFor` used only to learn the sea's fish there; whether the evening's
  gathering and the haul meet when the colony comes to help (the haul waits for them until the last haul hour).
- The horse-breakers: a colony animal led over with the game's `Goto` and held by the camp work's `ForceWait`, its hours
  counted only while a breaker is at work with it; whether a pet with a master keeps wandering back (after half a day the
  schooling is given up and the fee carried back).
- The herds sold: two colony animals set to the herders' faction and added to their visit's group (or sent off the land on
  their own, as the stranger's pet given away is), whether they leave with it on every map.
- The whale's share delivered by courier with its count by kind, and half of it with the cook coming home.

## Mods that would help

From `docs/player-mods/` first. Already enabled and used here: Vanilla Animals Expanded (the Indian elephant, the camel, the
zebra and the tapir), Dubs Bad Hygiene (the primitive well), Odyssey (the sea's fish and the macaw), Vanilla Fishing
Expanded (the fish where Odyssey is off) and Quiet Wonders (the splash at the haul and the well).

Subscribed but not enabled, for 1.6 and 1.7: Medieval Total Rim: Animals
([3806262056](https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056)) would give the horse-breakers and the
herders of the old ages their own breeds of horse, cattle and dog (picked by name, softly, if the player enables it). No
mod in the list adds a whale, a boat on the water or a well of the old ages; none is needed for these, as the whale stays
off the map and the well and the net use what the game and the enabled mods have.
