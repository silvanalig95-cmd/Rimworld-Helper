# Content round 8: the colonists' own lives, life between them, and dreams

The player's word of 28 November 2026, after the list of categories: "add more content in the categories you listed ...
except maybe decrees, since too many makes it confusing", and then "content round then please". This is the part of the
round for the colonists' own lives, life between the colony's people and dreams (prefix `R8L`): thirty-five pieces, all
inside the frames there are. Four personal stories (`ArcDef`), five wishes (`WishDef`), three life goals
(`AspirationDef`), three ambitions (`AmbitionDef`), four moments between people (`SocialEventDef`), three shared memories
(`SharedMemoryDef`, with their talk), three quirks (`QuirkDef`, with their journal lines, dreams and a word over the head)
and six dreams that change something (`DreamDef`), with the quirks' three dreams beside them.

What every piece keeps to:
- **The frames there are.** No new system, window, setting, saved collection or `Sched` offset. What a story or a wish
  needs to remember it keeps in the fields they already save (a story's `key` and `tag`, a wish's `subjectKey`,
  `baseline` and `targetValue`); the sparring bout and the hour's caches are kept for one game only (`R4LGameCache`),
  as the bouts themselves are not saved either.
- **On the map, with a real effect.** Every story ends in something the game keeps (a supper, practice, a passion, a
  friendship in the social web); every wish's promise sets something going that the player sees (an afternoon at the
  water, a walk out to the new animals, a bill at a bench, a work party of repairs, plants marked for harvest); every life
  goal marks its skill when reached; every ambition plays its scene when reached; every moment teaches a little or leaves a
  memory; every one of the six dreams gives practice, research or a wish. `python3 Tools/lives_impact_audit.py` shows
  none of them with a problem and all of them changing the game.
- **Text.** Stories, wishes, life goals and ambitions keep the flavour style (the player's 20 November 2026 rule), true to
  the map; moments, memories and their talk, quirks, dreams, the words over the head, messages and the reasons on a wish
  are plain. Lines said aloud are one sentence.
- **Every age.** Each piece has lines tagged `[tribal]`, `[medieval]`, `[industrial]`, `[spacer]`, `[lowtech]` or
  `[!lowtech]` where an age sees it differently (the stories had none before); what is hunted, dug, cooked or made is the
  colony's own, so it takes the form of the age by itself.
- **The full mod pool.** Nothing is picked by a fixed name: the seam is any resource rock of the game's or a mod's, the
  food put up is any recipe of any of the colony's benches whose food keeps and is made of meat (the game's pemmican,
  Vanilla Cooking Expanded's tins, Alpha Bees' preserved meat), the herbs are any wild plant the game harvests as
  medicine, the water is the play-outs' own water place (Living Waters' and Waves' waters count), the newcomers are the
  living land's own (`Nature/NewcomerArrivals.cs`, drawn from every mod's biomes). `python3 Tools/poolcheck.py` is OK.
- **The gods are unseen.** No piece names or means a god.
- **The colony is the family.** Nothing reads kin. Whom a story leans on is chosen by how the two feel about each other
  (`R8LLives.FondestOf`), the hunter and the sparring partner by skill and opinion, never by blood.
- **Harm.** One piece can hurt: the sparring bout. It is the colony's own bout (`Harm/DrillBouts.cs`, the form "spar"):
  pulled blows that only show, one in twenty-five landing for real, through the shared budget (`HarmKinds.Drills`,
  `HarmSixMath.SparBlowChance`), shown by the hurt one's word, the other's apology and a mark over them, tended by the
  game's own doctor. Only with answers played out on the map, in the evening, in weather fit to be out.
- **No countdowns** anywhere, and no em dashes.

## What there was, counted

Counted on 28 November 2026 from the defs (the skill a piece is about read from its fields and, where it has none, from
the words of its label and summary; the ages and seasons from its tagged lines; a rough reading, but the gaps are
plain):

| Frame | All | Skills with the fewest | Ages (pieces with a line tagged) | Seasons (pieces with a line tagged) |
|---|---|---|---|---|
| Personal stories | 56 | the hunt 0, fighting up close 0, mining 0, cooking 1, doctoring 1 | none | winter 3, snow 2, summer 1, none in spring or autumn |
| Wishes | 144 | mining 2, the hunt 4, fighting up close 4, doctoring 6, talk 7 | low-tech 20, tribal 19, spacer 16, medieval 4, industrial 1 | winter 58, spring 10, summer 7, snow 7, autumn 5 |
| Life goals | 120 | marking mining 1 (cells dug), cooking 1 (meals), fighting up close 1 (a master's level) | tribal 18, low-tech 10, spacer 6, medieval 3, industrial 3 | winter 7, spring 3, summer 1 |
| Ambitions | 73 | mining 3, fighting up close 4, animals 4, the hunt 5, study 5 | tribal 10, low-tech 7, medieval 5, spacer 4 | winter 8, spring 5, autumn 4 |
| Moments between people | 145 | the hunt 0, mining 0 of its own (three general side-by-side ones include it), the bench 1 | tribal 19, medieval 19, industrial 13, spacer 13 | by the moment's tags; none for a storm |
| Shared memories | 51 | the hunt 0, fighting 0, art 0, talk 0 | - | - |
| Quirks | 78 | the hunt 0, building 0 | tribal 9, low-tech 4, spacer 1 | winter 3 |
| Dreams | 296, of them 77 changing something | of the 77: no practice at building, no research moved, none in spring, one in summer (the heat wave's omen), two in autumn | low-tech 25, tribal 23, spacer 13 | winter 19, summer 3 |

The lands: no wish or story went down to the coast, a lake or a river, none gathered what grows wild, and only one life
goal named the mountain. The living land's new state: no story, wish or moment read the newcomers from other lands, the
season's character or the year's extremes (they have their own events and council questions). So this part's pieces go
to the hunt, fighting up close, mining and cooking; to the summer and the autumn; to the water and what grows wild; to the
newcomers; and to building and study in the dreams.

---

## Personal stories

**S1. The first hunt** (`Rimfolk_R8L_Arc_FirstHunt`; the hunt, every age)
- **When:** someone grown the colony sets to hunt who is still poor at it (Shooting 8 or less), a hunter at home who also
  hunts and is good and much better (10 or more, four levels more) and thinks well of them, and three head of game or more
  on the land.
- **Asks of them:** days out with the hunter (a real mentorship, practice at shooting), a talk about the land and its
  tracks, and their own first kill (the game's record).
- **On the map:** the game's hunting; the talk; at the end a supper of the kill for everyone (a feast at the table).
- **Ends:** "the first kill": a good memory, the hunter proud of them (opinion), the two friends, sometimes a passion.
- **Not a duplicate of:** a calling (a child at a grown-up's side), the apprentice's masterwork (crafts), at the healer's
  side, a trade of their own (work that fell to them, no teacher), the hunters' year (an ambition).

**S2. The seam** (`Rimfolk_R8L_Arc_Seam`; mining, the mountain lands)
- **When:** someone grown who mines for the colony (Mining 3 or more), and ore showing in the rock near them where the
  colony can see it: a few blocks of one resource rock together, any of the game's or a mod's. Likelier on mountains,
  hills, caves, canyons and cliffs.
- **Asks of them:** days at the rock face (thirty more cells dug), then the seam marked and dug out, then telling someone.
- **On the map:** when the days at the rock face are done, the seam's blocks are marked for the game's own mining; the
  colony's miners dig it out; the talk.
- **Ends:** "the rock's own": a good memory, practice at mining, sometimes a passion. Fizzles if it is never dug.
- **Not a duplicate of:** a home in the mountain (a life goal of cells dug), the deep drill wish, the seam events of the
  living ground (`Nature/Ground*`), the round's own life goal "a miner's eye".

**S3. A dish from home** (`Rimfolk_R8L_Arc_DishFromHome`; cooking, every age)
- **When:** someone grown who cooks for the colony (Cooking 4 or more), here twenty days or more, with a stove or a fire to
  cook at.
- **Asks of them:** a talk about the dish, then eight meals cooked while they work it out.
- **On the map:** the cooking; at the end a supper where they serve it to everyone.
- **Ends:** "a taste of home": a good memory and practice at cooking. The lines say what the dish is in each age (a stew in
  the ground, a feast-day pie, a bowl from a cheap place, a packet from the ship made properly).
- **Not a duplicate of:** finding home (a newcomer's belonging), better food (fine meals stocked), a cook's five hundred
  meals, the round's own life goal "the cook they talk about".

**S4. Sparring partners** (`Rimfolk_R8L_Arc_Sparring`; fighting up close, every age)
- **When:** someone grown who loves fighting up close (a passion, Melee 12 or less) and a partner at home who is good and
  better (6 or more, three levels more), neither disliking the other, never rivals.
- **Asks of them:** the asking (a talk), two evening bouts, a level gained.
- **On the map:** the colony's own bouts in the open (`Harm/DrillBouts.cs`, the form "spar"): called once an evening when
  both are free and the weather allows, the two take their places, salute, trade pulled blows and say their word at the
  end; each finished bout teaches them a little. One in twenty-five lands for real (the shared harm budget, shown by word
  and mark; the next line of the story says so, `[blow]`). With answers not played out, practice at fighting by the game's
  own means (a dummy, Misc. Training's targets, a fight) moves it on instead.
- **Ends:** "a fair match": both a good memory of each other, friends, practice. A real fight between them ends it.
- **Not a duplicate of:** the drills decree (everyone, a decree), the fighters' spar of the magic classes (A RimWorld of
  Magic's fighters, by chance), a fear faced (training for an enemy), grudging respect (rivals).

## Wishes

**W1. An afternoon at the water** (`Rimfolk_R8L_Wish_Water`; summer, the coast, a lake or a river)
- **When:** a hot day (summer, or 30 degrees), warm enough for the water, and shallow water open to the sky near the
  colony (the play-outs' own water place).
- **Promised:** an afternoon at the water with whoever is free (a gathering there, 11 to 17). With answers not played
  out, they walk down to the water. **Granted:** when it happened. A good memory.
- **Not a duplicate of:** the fishing spot, the bath and hot water (buildings), cool clothes and a cool room, the summer
  evening (a moment).

**W2. A look at the newcomers** (`Rimfolk_R8L_Wish_Newcomers`; the living land)
- **When:** animals from other lands have come onto the land (the living land's newcomers, not gone again), one is in
  sight and is no hunter of others, and someone keen on animals or curious would like to see them.
- **Promised:** they walk out to where one is and watch it a while (a visit). **Granted:** when it happened; practice at
  animals instead of a mood.
- **Not a duplicate of:** a pet, a hunt, the stray (a story), the tame animal of their own.

**W3. Meat put up for the winter** (`Rimfolk_R8L_Wish_Preserve`; autumn, cooking, the cold lands)
- **When:** autumn on land with a real winter, sixty raw meat or more in store, and one of the colony's benches can make a
  food of it that keeps a month or never rots, with what it needs in store.
- **Promised (or done by themselves):** a bill for three at that bench, first in its list. **Granted:** when two runs more
  of it are in store than when it was asked.
- **Not a duplicate of:** the smokehouse (a building), the long store (an ambition of pemmican), the winter cache
  (tribal), the harvest before the frost.

**W4. The colony mended before the cold** (`Rimfolk_R8L_Wish_Mend`; autumn, building)
- **When:** autumn on land with a real winter, and five or more of the colony's buildings at home damaged.
- **Promised:** a work party of the game's own repairs, with the gaps in the roofs patched (three builders, by day).
  **Granted:** when two in three of those it named are whole again.
- **Not a duplicate of:** the mending days (a decree after an attack), a clean colony, the fence down (an event).

**W5. The wild herbs gathered** (`Rimfolk_R8L_Wish_Herbs`; doctoring, what grows wild)
- **When:** four or more ripe wild plants whose harvest is medicine growing out of the colony's fields, and someone who
  doctors (or loves it).
- **Promised (or done by themselves):** each is marked for the game's own harvest. **Granted:** when seven in ten are in
  and the colony's hands brought in half as many harvests (a blight or the deer taking them lets it go without blame).
- **Not a duplicate of:** healroot put by (a stock), the healing garden (an ambition of a grown crop), the harvest before
  the frost (the fields).

## Life goals

**G1. A miner's eye** (`Rimfolk_R8L_Asp_MinersEye`): someone with a passion for mining; Mining 10, three levels more at
least; sparked by the seam or the rock face. *Not a duplicate of:* a home in the mountain (cells dug), mastery (any
passion to 15).

**G2. The cook they talk about** (`Rimfolk_R8L_Asp_TalkedAboutCook`): someone with a passion for cooking; Cooking 10,
three levels more; sparked by a dish from home served. *Not a duplicate of:* a cook's five hundred meals (a count),
mastery.

**G3. Able to hold my own** (`Rimfolk_R8L_Asp_HoldMyOwn`): a young one (13 to 19) who can fight, never one whose faith
forbids it; Melee 8, three levels more; sparked by a fight or a spar seen. *Not a duplicate of:* a fighter up close (a
master's 14), the warrior's count, not a child any more (a story).

Each marks its skill when reached (`GoalRewardMath.SkillFor`): it never slips and comes a little faster.

## Ambitions

**A1. Into the rock** (`Rimfolk_R8L_Amb_IntoTheRock`): four hundred cells dug by the colony's people while it runs (the
game's record), only with someone mining. **Reached:** the diggers' supper. *Not a duplicate of:* stone and mortar (walls),
raise the walls, a home in the mountain (one person's goal).

**A2. Ready hands** (`Rimfolk_R8L_Amb_ReadyHands`): two grown people at Melee 6 or more; never pitched by one whose faith
forbids fighting. **Reached:** a cup raised to them. *Not a duplicate of:* hold the line and a ring of iron (defences built),
the hunters' year (tribal shooting), the drills decree.

**A3. Hands for the herd** (`Rimfolk_R8L_Amb_Handlers`): two grown people at Animals 6 or more, pitched only with three or
more of the colony's own animals (`R8LGoal_Handlers`). **Reached:** an evening outside for the herd's keepers. 
*Not a duplicate of:* the menagerie (tamings and a barn), the herdmaster's seat, nobody is the only one (a doctor and a cook).

## Moments between people

Each a share of the day's draw, between two who are near each other, read from the map; plain words; every age's lines.

**M1. Back from the hunt** (`Rimfolk_R8L_Soc_BackFromHunt`): one at the game's own hunting job (which carries the kill
home) and one outside near them; the two walk the last stretch together and talk it over. A small good memory each
(opinion, belonging instead of mood) and the shared memory of the hunt (R1). *Not a duplicate of:* the hunters' rivalry, a
race at the work, the newcomer's way.

**M2. At the rock face** (`Rimfolk_R8L_Soc_RockFace`): two mining side by side; one shows the other where the rock will
split. The one shown learns a little mining; the shared memory of the rock face (R2). *Not a duplicate of:* good company at
the work (friends at any work), the newcomer's way (a newcomer's trick), old and small hands.

**M3. A second pair of eyes** (`Rimfolk_R8L_Soc_SecondEyes`): two at the benches (crafting, smithing, tailoring, art); one
looks over the other's piece and shows where it could be better. The one shown learns a little; a good memory. 
*Not a duplicate of:* a fine piece shown round (`bMadeFineDays`), a lesson (a mentorship), the apprentice's masterwork.

**M4. Sitting out the storm** (`Rimfolk_R8L_Soc_StormIndoors`): a storm over the colony (the moment's own weather), the
two indoors, one at a meal or their free time; they count the thunder and talk. A small good memory each (a little comfort)
and the shared memory of the storm (R3). *Not a duplicate of:* caught in the rain, stamping in the cold, storms mean death
(a quirk), a long talk.

## Shared memories

Each given by its moment to the two who were there (the fifth round's own effect, `R5TMemoryEffect`), talked over by the
talk that exists (an opening, a reply and a close, thirty-eight lines each, in every voice), and fading in its time.

**R1. Back from the hunt** (`Rimfolk_R8L_Mem_Hunt`): "came home together from the hunt in the summer of 5503". 
*Not a duplicate of:* hunted together (a mission's), the hunters' year.

**R2. The rock face** (`Rimfolk_R8L_Mem_RockFace`): "worked the rock face in the autumn of 5504 side by side". 
*Not a duplicate of:* built something together, the spring sowing.

**R3. The storm** (`Rimfolk_R8L_Mem_Storm`): "sat out the storm in the spring of 5503 together". *Not a duplicate of:*
the winter evenings, a long night together.

## Quirks

Each picked up after a memory of the round, at a small chance, toward the two a colonist holds at most, fading in its
time, with journal lines in six voices, a dream of its own and a word over the head when it fits
(`R8LLives.Bubbles`, hooked into `Immersion/HabitBubbles.cs`; the pools in
`Defs/FlavorPoolDefs/Rimfolk_Round8_Together_Bubbles.xml`).

**Q1. Says a word over every kill** (`Rimfolk_R8L_Quirk_WordOverKill`): from coming home from the hunt or a first kill.
**Shows:** beside a fresh kill, a few hours dead. *Not a duplicate of:* a battle ritual, a soft spot for strays, knows
every trail.

**Q2. Leaves a mark on the rock** (`Rimfolk_R8L_Quirk_MarksTheRock`): from the rock face or the seam. **Shows:** while
mining. *Not a duplicate of:* taps the roof before digging (safety), collects pretty stones.

**Q3. Says what the weather will do** (`Rimfolk_R8L_Quirk_ReadsTheSky`): from sitting out the storm; children too; passes
to those close. **Shows:** out in the open in the morning. *Not a duplicate of:* storms mean death, stands in the rain,
watches the stars, needs the open sky.

## Dreams that change something

Fields as in `Council_Dreams.xml`; first person, plain, every voice.

**D1. The rafters** (`Rimfolk_R8L_Dream_Rafters`; a passion for building): Construction practice (400). 
*Not a duplicate of:* the craft dream (the dreamer's own best skill), the mountain (steadied).

**D2. The sowing** (`Rimfolk_R8L_Dream_Sowing`; spring, a passion for growing): Plants practice (400). 
*Not a duplicate of:* the garden (a wish for greenery), the plants' quirk dream.

**D3. The answer** (`Rimfolk_R8L_Dream_Answer`; a passion for study; notable): a tenth of what is left of the research in
hand, 400 at most. *Not a duplicate of:* the pages (a quirk's practice), understanding (a goal's practice).

**D4. Cool water** (`Rimfolk_R8L_Dream_CoolWater`; summer): the wish for an afternoon at the water (W1). 
*Not a duplicate of:* the omen of the heat wave.

**D5. The larder** (`Rimfolk_R8L_Dream_Larder`; autumn, a passion for cooking): the wish for meat put up for the winter
(W3). *Not a duplicate of:* the omen of the cold, at the stove (practice).

**D6. A pattern** (`Rimfolk_R8L_Dream_Pattern`; a passion for crafting): the wish for something new at the bench
(`Rimfolk_R4L_Wish_NewMake`). *Not a duplicate of:* the spark and the shape (inspiration), the bench (a story's).

The quirks' dreams: the tracks (Q1, Shooting practice 150), the deep face (Q2, Mining practice 150), the storm coming (Q3,
a nightmare, a mood only).

## Files

- `Defs/ArcDefs/Rimfolk_Round8_Lives_Arcs.xml` (the stories and their talks), `Defs/WishDefs/Rimfolk_Round8_Lives_Wishes.xml`,
  `Defs/AspirationDefs/Rimfolk_Round8_Lives_Aspirations.xml`, `Defs/AmbitionDefs/Rimfolk_Round8_Lives_Ambitions.xml`,
  `Defs/ThoughtDefs/Rimfolk_Round8_Lives_Thoughts.xml`, `Defs/DreamDefs/Rimfolk_Round8_Lives_Dreams.xml`,
  `Defs/SocialEventDefs/Rimfolk_Round8_Together_SocialEvents.xml`, `Defs/SharedMemoryDefs/Rimfolk_Round8_Together_Memories.xml`,
  `Defs/FlavorPoolDefs/Rimfolk_Round8_Together_Talk_Memories.xml`, `Defs/QuirkDefs/Rimfolk_Round8_Together_Quirks.xml`,
  `Defs/FlavorPoolDefs/Rimfolk_Round8_Together_Bubbles.xml`.
- `Languages/English/Keyed/Rimfolk_Round8_Lives.xml` (`CC_R8L_*`).
- `Source/ColonyCouncil/Arcs/Round8Lives.cs` (classes `R8L*`: four story workers, five wish workers, one ambition goal,
  the quirks' words over the head), `Source/ColonyCouncil/Arcs/Round8LivesMath.cs` (`R8LMath`, linked in
  `Tools/Tests/Tests.csproj`), the test `Tools/Tests/Round8LivesTests.cs`.
- Shared files touched: `Source/ColonyCouncil/Immersion/HabitBubbles.cs` (one line: `R8LLives.Bubbles(Add);`),
  `Tools/Tests/ImmersionTests.cs` (the three new spoken pools), `Tools/Tests/ArcTests.cs` (the ages' tags, which every
  story line already reads through `Flavor.AddEraTags`, and the sparring story's `[blow]`, allowed on story lines),
  `Tools/Tests/Program.cs` (the test appended), `Tools/Tests/Tests.csproj` (the math linked). The words for what sparked
  a life goal (`CC_Asp_Spark_thought_*`, as `SaveWordsTests` asks) are in the round's own keyed file. No `Sched` offset, no
  saved collection (so nothing for
  `Tools/save_estimate.py`), no Almanac keyword changed. The moods are not in `Tools/Balance/Rates.cs`, as the earlier
  rounds' are not.

## Not tried in the game

None of it has run in the game; every static check and test passed. Worth watching in play:
- The sparring bout started from a story (`DrillBouts.Begin` with the form "spar", outside the decree and the magic
  classes' spar): that the two walk to their places, salute, trade blows and the story counts the bout once it ends.
- The seam's marking: that the cells found are reachable mining for the colony's miners on every map (they are checked
  reachable from the miner when the story begins).
- The visit to a newcomer animal (`PlaySpot.Place` with an animal as the place): the visitor goes to where it stood when
  the visit began; a moving animal may have wandered a little.
- Which benches offer a food that keeps from meat in the player's list (the game's pemmican, Vanilla Cooking Expanded's
  canned meat, Alpha Bees' preserved meat), and that each counts in the stores (`resourceCounter`).
- Wild plants harvested as medicine in the player's biomes (the game's wild healroot; Wild Crops and the Biome
  Compatibility Project may add more).

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

Nothing here needs a mod the player hasn't enabled. Of the subscribed mods that are off:
- **Medieval Total Rim: Animals** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; catalogued for 1.6
  and 1.7, needs Medieval Total Rim: Core, 3806242927): more game for the first hunt and more breeds for the herd's
  handlers.
- **Vanilla Food Variety Expanded** (https://steamcommunity.com/sharedfiles/filedetails/?id=3334272487; catalogued for
  1.5 to 1.7): a cookbook and more dishes for the cooks; the dish from home and the cook's life goal read whatever the
  colony cooks, so they would show its dishes without a change.
- Not suggested: **Misc. Training Medieval Retexture** (3271602770) would give the training targets a medieval look, but it
  is catalogued only up to 1.6; **Medieval Overhaul Deep Vein Mining** (2942453140) would add seams for the seam story, but
  it needs Medieval Overhaul, which stops at 1.6.
