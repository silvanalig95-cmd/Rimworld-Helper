# Content round 10: quests at home and storylines (2 December 2026)

The player's word of 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep
going until i have no tokens", after the earlier ask for more content in the existing categories, "except maybe decrees,
since too many makes it confusing". This is the part of the round for the quests at home and the storylines (prefix
`R10Q`): six single quests at home and two storylines, inside the frames there are (the missions in the Quests tab,
`Missions/`; the storyline frame, `Storylines/`). No new system, window, setting, saved collection or `Sched` offset; no
decree. The review just merged (0.354.0, `docs/review-quests-storylines.md`) is kept throughout: no part open for good,
nothing waiting on a pack, the quest guard untouched; neither storyline brings a fight, so neither touches the harm budget,
and neither has a god's doing in it.

## The gaps

What the fourteen quests at home and twelve storylines covered before, and what was thin:

- **Skills.** Shooting and melee (the young fighter, the outlaw, the camp's night), medicine (the messenger, the sickness),
  animals (the tame one, the sick animal, the herd), social (the dispute, the quarrel), intellectual (the book), crafting and
  art only as one wedding piece, mining and building only through the well's lent hand. Nobody asked the colony to smith,
  build, mine, cook or cut anything for them at home.
- **Seasons and the land.** The cold months had the seed kept cold (and, among the other missions, the ice harvest, fuel and
  winter cloth); summer, the dry months, deep snow and the colony's own rock had nothing.
- **Who asks.** Always a neighbouring people, or the colony's own dream. Never one old person for themselves, never someone
  who ran from their own people.
- **Storylines.** Trade, medicine, animals, a beast, a relic, the gods, diplomacy, children, raiders, a well, a vault and a
  grave. Nothing of a craft passed on, and nothing of the colony standing between a person and their people.

## The six quests at home

Each is offered in every age's form (a tribe's, the middle ages', the modern and spacer peoples' and the Empire's own), pays by
the asking people's age as the quests at home do (a tribe in goods), and is drawn at the quests at home's own small share of
the missions' one draw (`MissionPool`), not again for a season.

1. **An old fighter's weapon mended** (`HappeningWorker_MissionR10QMend`; smithing, any season). An old fighter of theirs walks
   to the gate with a blade of their people's ways (any loaded blade that wears and has a quality: `ThingRoles` Blade), worn to
   a quarter or so, and leaves it, set aside and forbidden. The colony's crafters carry it to a bench that makes weapons and
   mend it there as part of their smithing work (`WorkGiver_R10QMend`): its condition comes back as they work, sparks fly
   (Quiet Wonders' first), and they learn Crafting the game's own way. Whole, their people come for it and pay; half done
   when the days are up, half the pay. Never left in a pack: anyone else holding it sets it down again.
2. **A shelter on their road** (`HappeningWorker_MissionR10QShelter`; building, any season). A 9 by 9 plot is marked by the
   map's edge where their people come in. The colony builds a room in it, roofed all over, six cells or more, with a door and
   a bed, a bedroll or a sleeping spot, with whatever it builds with. Once it stands their surveyor walks in, looks it over,
   says so and pays in person; the shelter stays the colony's.
3. **A seam in the rock** (`HappeningWorker_MissionR10QSeam`; mining, the colony's own rock). Their prospector walks to a
   rock face the colony can reach and taps it for an hour (chips flying); then the seam shows: three to twelve cells of the
   game's own ore of any kind the loaded mods scatter in rock, set in the face and marked for the colony's miners (rock chips
   and dust, Quiet Wonders' first). Dug out and stored by the day, their carts take their share, about half of what an
   ordinary miner gets, and the rest is the colony's; half of it, they take that.
4. **A dish their old one remembers** (`HappeningWorker_MissionR10QDish`; cooking, any season). One of the colony's cooks
   makes a fine or lavish dish of their people's ways (any loaded dish: `ThingRoles` Feast) at one of its stoves, from twelve
   of its own raw food, as part of the cooking work (`WorkGiver_R10QCook`; a little smoke off the pot where Quiet Wonders is
   on); the dish is set aside, forbidden. The old one walks in, sits down and eats it, says how it tasted, pays and goes
   home; a cook of Cooking 10 or more makes it as they remember it, for a quarter more. If they can't come, their people
   take it home to them.
5. **A firebreak in the dry months** (`HappeningWorker_MissionR10QFirebreak`; plant cutting, summer, a dry season of the
   land's climate or a drought year). A strip four cells wide by one side of the map is marked and its grass, brush and
   trees marked for cutting (never a crop in a growing zone, an anima tree or the tree not of this land); the colony's cutters
   do it as their work, and the wood is the colony's. Nine patches in ten cut by the day, their people pay; half, half. What
   is left is unmarked at the end.
6. **Their road cleared of snow** (`HappeningWorker_MissionR10QSnowRoad`; winter, deep snow). A road three cells wide from
   the edge of the map toward the colony goes into the colony's own snow-clearing area, and its cleaners shovel it. Nine
   cells in ten clear by the day, their people pay and their caravan (the game's own trader caravan) comes along the road to
   trade; half, half the pay and no caravan. Once it is over the road is taken out of the snow-clearing area again (the review of
   rounds 8 to 10).

## The two storylines

**S13, the master's last work** (`StorylineMaster.cs`, `Flows/MasterFlow.cs`; artisans first).
1. *The stay.* An old master carver stays three or four days as the colony's guest (meals and a bed) and carves at its art
   bench a few hours each morning (the game's sculpting look, chips of the master's own wood, stone or steel flying, Quiet
   Wonders' first). The colony's carvers may work alongside as part of their art work (`WorkGiver_R10QWatch`) and learn
   Artistic the game's own way. At the end the master leaves a real large sculpture (excellent, a masterwork one time in three,
   the master's name on it, packed to carry), and a card asks: keep it, or send it to their people's hall (their people come
   and carry it off; a little more goodwill). How much the colony learned (six hours or more, two or more, or none) decides
   what follows.
2. *A piece of the pupil's own.* With someone taught, the master asks to see a piece with that carver's name on it, good or
   better; their people come for it and pay its worth, a quarter more for an excellent one.
3. *The last visit,* a season later. The master has put the chisel down for good and comes once more with one of their
   people (or their people alone, if the master can no longer travel), bringing a last small piece for the colony, and stays
   the evening and the night. With a fine piece seen, the master sits with the pupil that evening and shows them the last of
   it (a good deal of Artistic, when the two are together).
Endings: declined; harmed; parted (nobody taught, or no piece); refused (the last visit turned away); heir; remembered; gone;
faded.

**S14, the deserter** (`StorylineDeserter.cs`, `Flows/DeserterFlow.cs`; any people that fields fighters, the mercenaries
first; by their ways a war band, a lord's host, a regiment, a guard, the Empire's legion).
1. *The stay.* A deserter stays three or four days as the colony's guest. On the first or second day the searchers (an
   officer and one or two others) come to the gate, and a card asks: hand them over (the deserter walks off with the
   searchers, and the officer pays where they stand), say nobody is here (the searchers walk round the colony for three
   hours, and find the deserter all the same one time in six to a little over half, less often the better the colony's
   speaker), or ask for a pardon (the colony's best speaker walks over in their free time and talks with the officer, learning a little Social from it; the
   better the speaker and the better the colony stands with their people, the likelier, one in ten to six in seven; nobody
   coming within eight hours, the officer takes their own).
2. *The fine.* Hidden, the deserter goes on after the stay; their people hear of it and ask a fine (half as much again as
   the reward), collected from the stores at the gate. Refused or not paid: a grudge.
3. *The oath.* Pardoned, or the fine paid, the deserter comes back and asks to join; taken in, they walk to the gate and join.
Endings: declined; handed over; taken (found, or no pardon); harmed; grudge; joined; went away; gone; faded. Nobody fights:
the searchers take their own when they find them.

## What every piece keeps to

- **The colony's people only through their work.** Every job a colonist does here is given by the game's own work types
  (smithing, cooking, art) or by `Together.When` in their free time, so nobody drafted, in a break, downed or on the player's
  order is pulled away; the quests themselves start no colonist's job.
- **Never open for good, never waiting on a pack.** Every stage has a time or a fallback; the weapon and the dish are kept
  aside, and a weapon picked up by anyone but its mender is set down again; their people coming for something are waited for
  a day and a half at most. The storylines' parts end at the frame's `StorylineMath.Overdue` like every other.
- **Real and fair.** Silver or a tribe's goods by the quests at home's own scale; the seam pays in ore, the colony keeping
  more than half; the snow road brings their caravan; the master's piece is a real work of art; the deserter joins.
- **Text.** Quest texts, terms, cards, messages and lines said aloud are plain; no countdown outside the terms; lines said
  aloud one sentence. No gods, no family mechanics.
- **The full mod pool.** The weapon (`ThingRoles` Blade), the dish (`ThingRoles` Feast), the ore (every loaded resource rock)
  and the benches (any that makes weapons, meals or art) are read from whatever is loaded, with the game's own as the
  fallback; nothing is named but the game's own sculptures and blocks.
- **Quiet Wonders.** Sparks at the smithy, chips at the art bench and the finished piece, smoke off the pot, rock chips where
  the seam opens and where the prospector taps (`QWSweep.Sparks`, `Wreck`, `Smoke`, `Stone`), the game's own as the fallback.

## Files

- Code: `Source/ColonyCouncil/Missions/R10QMath.cs` (pure, linked in the tests), `R10QQuests.cs` (shared helpers, the marked
  ground's overlay, the jobs and work givers, dev actions), `Workers_MissionR10Q.cs`, `Workers_MissionR10Q2.cs`;
  `Source/ColonyCouncil/Storylines/Flows/MasterFlow.cs`, `DeserterFlow.cs`, `StorylineMaster.cs`, `StorylineDeserter.cs`.
- Defs: `Defs/MissionDefs/Rimfolk_Round10_Quests.xml`, `Defs/MissionDefs/Rimfolk_Round10_Storylines.xml`,
  `Defs/StorylineDefs/Rimfolk_Round10_Storylines.xml`, `Defs/Misc/Rimfolk_Round10_Quests_Jobs.xml`,
  `Defs/FlavorPoolDefs/Rimfolk_Round10_Quests_Lines.xml`; words in `Languages/English/Keyed/Rimfolk_Round10_Quests.xml`.
- Test: `Tools/Tests/Round10QuestsTests.cs`; the lists raised in `StorylineTests.cs` (S13 and S14) and
  `NeighboursFourTests.cs` (the missions' one draw).
- Dev mode: "Round 10 quests: offer one now...", "Round 10 quests: what the open one waits for comes now", "Storylines:
  start the master's last work now", "Storylines: start the deserter now"; the storylines' parts also answer the frame's
  "Storylines: what the open part waits for comes now".

## Not tried in the game

Everything was read, built and checked by the tests; none of it was played. Worth a look: the old fighter's weapon carried
to a fuelled smithy and its condition climbing; a shelter built in the marked plot and the surveyor walking into it; the seam
appearing in a rock face and the share collected; the old one eating the dish at the colony; the strip's plants marked and
cut, and unmarked at the end; the snow road in the clearing area and the caravan along it; the master carving with a
colonist beside them and the piece on the card; the searchers walking round the colony after "nobody is here", and a speaker
walking to the gate to ask for a pardon.

## Mods that would help

From `docs/player-mods/mods.tsv`, subscribed but not enabled:

- **Tasty Armory - Core** (https://steamcommunity.com/sharedfiles/filedetails/?id=3469863391; 1.5, 1.6 and 1.7) with its
  **High Medieval** (https://steamcommunity.com/sharedfiles/filedetails/?id=3480089301) and **Steppe Warriors**
  (https://steamcommunity.com/sharedfiles/filedetails/?id=3472989392) packs: blades with their own graphics; the old
  fighter's weapon is picked from every loaded blade, so they would come in with nothing to change.
- **Vanilla Food Variety Expanded** (https://steamcommunity.com/sharedfiles/filedetails/?id=3334272487; 1.5, 1.6 and 1.7):
  more fine and lavish dishes with their own graphics for the old one's dish, picked the same way.
- **Medieval Total Rim: Armory** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806247184; 1.6 and 1.7, with its
  Core, https://steamcommunity.com/sharedfiles/filedetails/?id=3806242927): medieval weapons for the old fighters of the
  middle ages.
