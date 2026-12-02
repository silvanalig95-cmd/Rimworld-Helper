# Review of the colony's practical helpers (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep going
until i have no tokens"; and their standing request for reviews: "testing whether everything works properly as intended,
whether it actually has also impacts on the game ... whether ... existing content ... can be just further enhanced". Never
reviewed as a whole: the helpers the player uses every day. The room planner and the floor picker, the base review and
its fixes, rooms read by what is in them (0.266.6), `RoomUtil.cs` and `RoomUseMath.cs`, the builders and the trees, build
priorities, the shelves' reserved slots (`Building/`); fields by the weather (`Fields/`); carrying and hauling (`Hauling/`);
the weapon and apparel picks, cards and swaps, and choosing the material from the gear tab (0.268.1) (`Weapons/`,
`Apparel/`, `Integrations/MaterialChoice.cs`); the item cards and things by role (`Items/`, `Things/`); the animals'
helpers (`Animals/`); the health helpers outside the ailments (`Health/`: bed rest, medicine by what is treated, the medics'
kits, tending someone from outside, the hospital's patients); `Standards.cs` and `Avail.cs`.

The fixed rules are kept by `Tools/Tests/ReviewPracticalHelpersTests.cs`.

## How it was read

- **The code**: the Harmony patches of these parts and what each does on a hot path (the job choice, the job driver's tick,
  things made, split and dropped, the bills' counts, storage's accepts, work givers' priorities, the info card's window,
  the food search); every job these parts start for a colonist or an animal, and whom it may start for (drafted, in a
  break, on the player's order, another people's animal, a wild one); what the planners offer and place (research,
  materials, the game's own build menu, the player's mods' buildings and floors); everything the base review offers to
  take down, and what the automation of the same name orders by itself; what is saved and what is kept between saves in
  the session.
- **The player's mods**: the room roles Rimfolk's rooms by what is in them name (every one is in the player's active
  mods: Ideology's, Biotech's, Anomaly's, Hospitality's, Dubs Bad Hygiene's, the framework's coma room); the fences and
  fence gates in the active mods (`buildings.tsv`: the game's fence and fence gate, Alpha Memes' restored ancient fence,
  Vanilla Furniture Expanded - Architect's brick fence, all walkable); the room themes' floors and furniture by name (each
  with the game's own after it). Replace Stuff is enabled: its replacing frames are frames, so what is said below of
  frames holds for them too.
- **The player's newest save** (Eastern Menistan, read with a script, `python3 -I`): 838 walls, 43 doors, 32 power conduits;
  three wall frames, a wall blueprint and a louvred door blueprint, and five of the built walls stood beside one of them
  when the save was made (the stubs' fault below could read those as leftovers). No fences or gates of the colony's
  yet (306 ancient fences of the ruins).

## What was wrong, and is fixed

1. **A pen's gate was read as a pointless door.** The base review's doors finding counts a door's open sides; a wall, a
   door or anything built like a wall closes one. A fence is walkable (people climb it; only animals are kept in), so the
   two lengths of fence either side of a fence gate counted as open: four open sides, "a door with no wall beside it",
   offered at a click to be taken down, and ordered down by itself with the automation "Take down what serves nothing"
   on. Every pen the colony fences would have lost its gate. A fence now closes a side as a wall does
   (`BaseReview.Closes`, `BaseReviewMath.ClosesSide`, by the game's own mark of a fence, so every mod's fence counts).
2. **The first lengths of a wall still going up were read as stubs.** A wall run of three or fewer that separates
   nothing and hangs off a proper wall is a leftover by the stubs' rule; the blueprints and frames of the rest of the
   wall aren't walls yet, so a new room built off a standing wall had its first finished lengths offered for taking down
   (and taken down by the automation), the builders undoing their own work. A run with a wall, door or fence still to be
   built beside it (its blueprint or frame, Replace Stuff's too) is no stub now (`BaseReview.BesideWallToCome`).
3. **A door in a wall still going up was read as pointless.** A door built before the walls round it (no wall beside it
   yet), or one in a partition still being built across a room (the same room on both sides until the partition stands),
   was offered for taking down. A door with a wall, door or fence still to come beside it is left alone now.
4. **The built part of a power line still being laid was read as an orphan.** A net of conduits with nothing on it is
   "conduits that connect to nothing", offered for taking down; a line half built towards a generator or a building
   still a blueprint is exactly that until the rest stands. The dead ends already looked for something being built beside
   them; the orphans now do too (`BaseReview.BuildingOnOrBeside`): a net with a blueprint or frame on or beside any of its
   conduits isn't offered.
5. **A floor picked in the floor picker was laid even when the colony couldn't build it.** The planner's choices (turns,
   door, style, floor, variants) are kept for the session, and the floor picked was used as it was. Loading another save
   in the same session (a younger colony, another scenario) kept the floor picked for the first one, and the planner
   placed blueprints of a floor of a research the colony hadn't done, which the builders could never lay. A picked floor
   now holds only while it is none or one the colony can lay now (`RoomPlanConfig.ChosenFloorHolds`), else the plan's own
   floor is used and shown; and another save loaded starts the planner's choices afresh, the materials remembered in the
   settings still coming back as before. The floor picker shows as chosen what the plan would lay (`CurrentFloor`).
6. **The freezer's airlock could be planned with a door the colony can't build, and walls of wood it may not have.** The
   airlock copies the freezer door's kind and material; a freezer made in a ruin keeps its ancient door, which no colony
   can build, and the blueprint went down all the same. A door the colony can't build now gives way to the colony's own
   (the planner's first door, of a material it has, by the planner's material picker). The airlock's two walls match the
   freezer's walls beside the door, as before; where those aren't plain walls they were the game's default material
   (wood), and are now what the planner would pick from the stores for two lengths of wall.
7. **The builders' trees kept an earlier save's marks.** Builders leave a tree in the way to the plant cutters, half a day
   at most; when each tree was marked, and whether any build on the map was free, were kept for the session by id and
   tick. Reloading an earlier save (an autosave after a mistake) left marks and looks "from the future": a look that said
   a build was free when none was held for as long as the game took to reach that tick again, and a mark from later than
   now never ran out. Another save loaded forgets both, and anything kept from later than now counts from now.
8. **The colony's hall for a people's sculpture was found by the game's room name only.** Round 7's work that stays
   (`Peoples/Events7/WorkThatStays.cs`, the sculpture for the hall) looked for the largest dining, rec or throne room by
   the name the game shows; a dining hall with an altar shows as a temple, a rec room with a table as a dining room, and
   0.266.6 made every other place read such rooms by their tables and games. It does here too (`RoomUtil.IsCommonRoom`).

The findings' words say so: a door "with no wall or fence beside it", and a door in a wall still being built, part of a
wall still being built and a conduit line still being laid "not counted" (`Rimfolk_Base.xml`).

## Made better

- **Quiet Wonders' dust where an animal knocks a stack over** (a mischievous temperament's moment), the game's own puff as
  the fallback (`QWSweep.Dust`).

## Read and left as they are (no fault found)

- **What the planners offer.** Everything the room planner, building ahead and a colonist's personal touch place goes
  through `Avail.CanBuild`, which asks the game's own build menu
  (research, the scenario, the ideoligion, the age; kept an hour); furniture variants, doors and floors offered are of
  what the colony can build; materials come from what is in stock (`MaterialPicker`, `MaterialCounts`), never steel or
  precious ones for a colonist's own plan. The themes' modded floors and furniture each have the game's own after them.
- **Rooms by what is in them.** The game's own counting (a dining table's eating surface, a recreation building's kind of
  joy) on the colony's own buildings; private rooms (bedrooms, barracks, hospitals, cells, nurseries, deathrest and
  containment rooms, Hospitality's guest rooms, Dubs Bad Hygiene's bathrooms and sauna, the coma room) never count as
  dining or rec rooms; kept a second; every role name is the player's mods' own. The old places that still go by the
  game's name (the faith clash's corner, a gathering's words) do so on purpose, to say what the map shows.
- **Carrying and hauling.** The job choice is replaced only for what can wait and never for the player's order or a job
  from the queue; the carry job reserves one thing and one cell at a time and the game releases them with the job; the
  "do until" bills count what pockets carry for Rimfolk only where the game wouldn't (not with "count equipped"); a job's
  leftovers are taken only when the pawn can reserve them; a material run takes from a stack only what the hands won't.
- **Build priorities, the shelves' reserved slots, drinks out of the freezer, fields by the weather.** They return at once
  unless something is set; a job given by hand is always taken; nothing is held up by what can't go ahead.
- **The animals' helpers.** Every moment, game, walk, hunt and round is for the colony's own animals only (`AnimalFacts.Ours`,
  `MoreHabits.Calm`), never one roped, ridden, in a group's lord or at work (`AnimalTempers.Free`); pets hunt wild prey only
  (no faction), the kill noted only when the hunter is the colony's; the herd count parts only with the colony's own
  livestock, never anyone's own, bonded, named or carrying young, and keeps a male and a female of each kind.
- **Gear.** The weapon and apparel picks only suggest; an order is the player's click (or "Wear all"), checked again as it
  is given (a path, burning, reserved, the colonist up and themselves). Colonists fill an empty weapon slot themselves only
  into an empty hand, as a sidearm or into the off hand, in their free time, safe, once a day. A hand-over and a trade check
  both again at the moment and set down beside them whatever didn't end up held. Choosing the material from the gear tab
  makes the mod's own bill and unticks only the other materials its ingredient takes.
- **Health.** Bed rest and medicine by what is treated keep the game's own answer where the rule has none and stand down
  with Smart Medicine (enabled in the player's list), filling in its per-injury care instead; tending someone from outside
  is the game's own tend with a medicine fetched and spent; the medics' kits leave a stock the player set by hand alone.
- **Saved references.** The haul book, the shelves, build priorities, the projects and the animals' records drop the
  destroyed, dead and gone before saving or as they go.

## What wasn't tried in the game

None of the above has been seen in a game. Worth a look: fence a pen with a gate and open the base review's page (the
gate isn't listed among the doors); start a new room off a standing wall and look at the page while the builders are on
it (no stubs offered, none taken down with the automation on); lay a conduit line towards a generator blueprint (no
orphans offered); pick a floor in the floor picker, load a younger save and open the planner (the plan's own floor); a
freezer in a ruin with its ancient door (the airlock's door is the colony's own).

## Mods that would help

None needed for these: the fixes read every mod's fence, wall, door and frame by the game's own marks, Replace Stuff's
(enabled) among them.
