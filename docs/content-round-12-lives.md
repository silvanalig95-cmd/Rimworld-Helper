# Content round 12: the colonists' own lives (2 December 2026)

The player's word of 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep
going until i have no tokens". This is the part of round 12 for the gaps the second review of the lives counted
(`docs/review-lives-2.md`, `Tools/lives_coverage.py`; prefix `R12L`): twenty-four pieces, all inside the frames there are.
Five personal stories (`ArcDef`), six wishes (`WishDef`), three life goals (`AspirationDef`), three ambitions (`AmbitionDef`),
three moments between people (`SocialEventDef`) with two shared memories (`SharedMemoryDef`) and their talk, and two quirks
(`QuirkDef`) with their knacks. No decree, no happening of the gods.

What the review found thin, and what this round chose for it, each piece for two gaps or more:

- **Fighting up close**, the thinnest everywhere: a blade of their own (a story), taught to fight and blades for those with
  none (wishes), keep my hand in (a life goal), everyone able to hold their own (an ambition), how to stand (a moment) and the
  first blade it leaves (a shared memory), practises with a blade at dawn (a quirk).
- **The hunt**: meat for the lean months (a story), out on the hunt and out after game once more (wishes), game of my own (a
  life goal), the land's own larder (an ambition), reading the tracks (a moment), waits for the clean shot (a quirk).
- **Mining** (one story): the old hand at the rock face; stone worth carving (a wish); carved from our own rock (an ambition).
- **Cooking** (two stories, two life goals): meat for the lean months and handing over the kitchen; cook for the whole colony.
- **Art's shared memory** (none): the evenings at the bench, from the winter carving and a carving by the fire.
- **The lands**: the rock face's lines told by the hills and the mountains; the lean months' by the jungle (the player's own
  land), the desert, the cold lands and the coast, its game the land's own; a seat by the water (the sea, a lake, a river); the
  land's own stone carved; the land's own larder.
- **The seasons** (stories bound to one: spring 3, summer 1, autumn 2, winter 2): the lean months in autumn, the blade in
  summer, the carving in winter; each any time on land with no seasons (the game's endless summer or winter), which is the
  player's land (`Eastern Menistan.rws`: the game's date keeper reads `PermanentSummer`).
- **The old** (one story, no wish, one ambition): the rock face and the kitchen (stories); a seat by the water, out after game
  once more and blades for those with none (wishes); keep my hand in (a life goal); waits for the clean shot (a quirk).
- **The teens** (no wish, no moment): taught to fight and out on the hunt (wishes); the three moments; a blade of their own and
  the winter carving ask a teen first; cook for the whole colony and game of my own (life goals); everyone able to hold their
  own counts the teens with the grown.

Who is old and who is a teen is the game's own: old from fifty in human years (a long-lived people at their own pace,
`Flavor.HumanAge`), as the lives' measure counts the old; a teen in the game's teenage stage (`HumanlikeTeenager`, another
race's stage by its name), under eighteen only for a race with none, and never a child (`R12LMath.Teen`). A teen does every
work the game lets them; the bouts' real blow is the shared harm budget's, which never falls on a child.

## What every piece keeps to

- **A reward in the game, not a mood.** The balance pass of 0.370.0 brought Rimfolk's good moods back to their targets. Every
  memory of the round has no mood of its own: practice instead (`RewardInstead`), a share of recreation (the seat), trust (the
  blades), a small chance of an inspiration (the stone, 5%), or the opinion of the one who taught them, which is what changes
  who works and talks with whom. What each piece pays off is in the game: rock and ore dug out, a mentorship, game hunted and
  food that keeps in store, a blade in hand, a supper cooked and eaten, a piece of art, a vein of fine stone, a seat that stays,
  a hunt, weapons in store, a skill marked, a student taken on, a knack. `Round12LivesTests` holds every memory to that.
- **The balance simulator** (`dotnet run -c Release --project Tools/Balance -- . --before Tools/Balance/before.json`), against
  the targets before and after (6 colonists): Rimfolk's mood well run +5.1 and +5.2 (target +3 to +6), average +2.0 and +2.1
  (0 to +3), neglectful -7.4 and -7.7 (-4 to -10), time at +12 or more 9% and 8% (rare), the neglected day off 0.79 and 0.88
  a colonist-year (under one). The run-to-run spread; no mood of the round adds to it.
- **Triggers that really come.** How often each can come is under each piece, with the player's save read for what it reads:
  five colonists, three of them fifty or more (Yun 53, McCoy 50, Gill 59), no teen yet; a hot jungle with no seasons; 4,417
  cells of rock on the map (eleven kinds, the rock and its ores); a river about 40 cells from the colony; tapirs, lemurs,
  cassowaries, tortoises and kiwis among its game (elephants too big for a hunt, terror birds, jaguars and a panther
  predators, never marked).
- **The frames there are.** No new system, window, setting, saved collection or `Sched` offset. A story keeps what it needs in
  its `key`, `tag` and `name`; a wish in its `subjectKey`, `subjectLabel`, `thingDef`, `baseline` and `targetValue`.
- **The full mod pool.** Nothing is picked by a fixed name: the rock is any of the land's rock and ore (Geological Landforms',
  Alpha Biomes' too); the game is safe game of the land's own kinds first (`BiomeAnimals.Of`, Vanilla Animals Expanded's,
  Alpha Animals', ReGrowth's; never a Pokémon); food that keeps is any recipe of the colony's cooking benches that keeps long
  and takes meat (the game's pemmican, Alpha Bees' preserved meat, a mod's survival food); the blade is any spare melee weapon in
  the stores the pupil may take up (the game's own rule, `EquipmentUtility.CanEquip`; Melee Weapons For All Post-Medieval Tech Levels'), or for the elder's
  wish the cheapest one the colony's benches make; the meal is the plainest the colony cooks (Vanilla Cooking Expanded's too);
  the piece is the smallest the colony's art benches make; the fine stone is any rock or ore whose stuff makes a finer piece
  (by its own beauty: the game's jade, gold, silver and marble, a mod's); the seat is round 11's choice of a bench (Alpha Props',
  Vanilla Furniture's); the land's stone and meat are the land's own. `python3 Tools/poolcheck.py` is OK.
- **Quiet Wonders' effects.** Its dust where the rock face and the vein are marked and dug out and where the seat is marked
  (`R11PLives.Dust`), its building dust where the piece and the seat stand (`R9PLives.SetDown`), its sparkles round someone
  taking up their blade (`R9PLives.Sparkle`); the game's own puff or heart when it shows nothing. Everything else plays out
  through the play-out engine (the lessons, the hand-over, the supper, the hunting party) and the game's own work (mining,
  hunting, cooking, carving, building) and the colony's own bouts.
- **Harm.** The one hurt of the round's own is the blade's evening bouts and the taught-to-fight wish's bout (round 9's): the
  colony's own bouts (`Harm/DrillBouts.cs`), pulled blows, one in twenty-five landing for real through the shared budget, shown
  by word and mark, never on a child. The hunts are the play-outs' and the game's own: safe game only, and the elder's hunting
  party may mark one head that can turn on its hunters only through the budget, named when it is marked (`HuntsBite`). The
  game's own risks stay the game's: mining, a young cook's food.
- **Nobody pulled.** Nobody drafted, in a break, downed or on the player's order is taken; a blade is taken up only by someone
  with nothing in hand, up and about, not drafted (`TakeUp`); the bouts call only those free (round 8's own `CanBout`).
- **The colony is the family.** Nothing reads kin: who teaches whom by skill, age and opinion both ways, a teen first.
- **Text.** Stories, wishes, life goals and ambitions keep the flavour style, true to the map; the moments, memories, quirks,
  messages, reasons and plans are plain. Every story, wish, life goal, ambition, moment and quirk has lines tagged `[tribal]`,
  `[medieval]`, `[industrial]` and `[spacer]` (the quirks too, where the review found the medieval and industrial forms thin).
  Lines told by the land (`[land:jungle]`...) only in the two stories whose workers add the map's lands to their lines' tags
  (a wish's and a moment's lines aren't told by the land, so they carry none). No countdowns, no em dashes, no god.
- **Nothing twice.** `python3 Tools/lives_coverage.py --check` passes: none the same as another, no trigger that can never be
  true; the one near pair it named (taught to fight beside round 9's bout) was reworded. `Tools/lives_impact_audit.py`: no
  problem, stories ending in something the game keeps 60 to 65, life goals marking a skill 63 to 66, ambitions setting
  something going 82 to 85, wishes thin 3 as before.

## The measure

`Tools/lives_coverage.py` now also counts the young and the old a moment's second role asks for (`roleB`), and the land a
worker reads by name (`Lands.Of(map)` with "jungle", "coast"...) or a line told only on that land (`[land:x]`); the measured
part of `docs/review-lives-2.md` is rewritten with it. Before and after this round, by the same measure:

| | Before | After |
|---|---|---|
| Fighting up close: stories, wishes, life goals, ambitions, moments, memories, quirks | 3, 7, 2, 1, 3, 0, 0 | 4, 9, 3, 2, 4, 1, 1 |
| The hunt: stories, wishes, life goals, ambitions, moments, quirks | 5, 10, 3, 3, 4, 1 | 6, 12, 4, 4, 5, 2 |
| Mining: stories, wishes, ambitions | 1, 4, 2 | 2, 5, 3 |
| Cooking: stories, life goals | 2, 2 | 4, 3 |
| Art: shared memories | 0 | 1 |
| Stories by season: spring, summer, autumn, winter | 3, 1, 2, 2 | 3, 2, 3, 3 |
| Stories by land: coast, hills, desert, jungle, cold lands | 0, 1, 0, 0, 0 | 1, 2, 1, 1, 1 |
| Wishes by land: coast, lakes and rivers, hills | 1, 2, 2 | 2, 3, 3 |
| Ambitions by land: hills, jungle | 1, 0 | 2, 1 |
| The old: stories, wishes, life goals, quirks | 1, 0, 8, 0 | 3, 3, 9, 1 |
| The teens: stories, wishes, life goals, ambitions, moments | 1, 0, 5, 0, 0 | 3, 2, 7, 1, 3 |

Left for a later round: the old still have one ambition of their own; the jungle, the desert and the cold lands are still
thin in the wishes and the life goals (a wish's lines can't be told by the land; a life goal of a land would need a reason to
be one); shared memories and quirks still read no land.

---

## Personal stories

Each takes a share of the colony's stories a year (`ArcMath.PerYear`, about four for six colonists) like every other, and can
begin only while its trigger holds.

**S1. The old hand at the rock face** (`Rimfolk_R12L_Arc_RockFace`; mining, the old, the teens first, the hills)
- **Gaps:** mining (one story), the old (one story); the hills' lines.
- **When:** an old miner (fifty or more, Mining 6 or 4 and keen, mining for the colony, here ten days), someone a generation
  younger (fifteen years) who can mine and knows three levels less, liked (opinion 5) and not ill-disposed back, never a rival
  (a teen first, then the youngest); a rock face near the colony's middle (within 45 cells, rock or ore with open ground
  beside it, never a wall of a room of the colony's). Likelier on hilly land.
- **On the map:** a talk about the rock; a dozen cells of the face nearest the colony marked for the game's own mining (ore
  first), Quiet Wonders' dust; a morning's lesson at the old one's side (the play-out engine's); the two at the face until
  two in three of the cells are dug out, the dust again.
- **Pay-off:** the rock and ore dug out (chunks, steel, silver, a mod's ores); a mentorship in mining (lessons whenever the two
  are together); practice at mining for both (400 and 200 instead of mood); the younger's good opinion (+10); friends.
- **How often:** whenever the colony has an old miner and a younger one. The player's save: Yun (53, Mining 11, a great
  passion) and Cait (35, Mining 4) or Myst (32, Mining 2); rock on the map. Within a year in that colony.

**S2. Meat for the lean months** (`Rimfolk_R12L_Arc_LeanMonths`; the hunt, cooking, the autumn, the lands)
- **Gaps:** cooking (two stories), the autumn, the lands (the jungle, the desert, the cold lands, the coast in its lines; the
  land's own game).
- **When:** autumn, or any time on land with no seasons; a hunter (Shooting 5, or 3 and keen; hunting for the colony, armed
  for it), a cook they get on with (Cooking 4); safe game near the colony (never a predator, nothing big or likely to turn,
  body 0.6 or more, within 80 cells), the land's own kinds first; a recipe for food that keeps the colony can make from meat.
- **On the map:** a talk about the larder; the game marked for the game's own hunting (a message names it); once it is down, a
  bill for one batch of food that keeps, first on the cooking bench, for the cook; once half a batch more is in store, it ends.
- **Pay-off:** the meat and a batch of food that keeps (sixteen pemmican, or a mod's); practice at shooting (300) and cooking
  (300); the cook's good opinion (+6); friends.
- **How often:** every autumn in a seasonal land with a hunter, a cook and game; any time in the player's jungle (its tapirs,
  cassowaries, tortoises; Myst hunts, McCoy or Gill cook) once the colony can make pemmican or survival meals.

**S3. A blade of their own** (`Rimfolk_R12L_Arc_Blade`; fighting up close, the teens first, the summer)
- **Gaps:** fighting up close (three stories), the teens, the summer (one story).
- **When:** summer, or any time on land with no seasons; a good fighter up close (Melee 8, or 6 and keen), and someone who can
  fight but carries nothing and knows little of it (Melee 4 or less), the two fond of each other (5 both ways), never rivals
  (a teen first); a spare melee weapon in the stores the pupil may take up.
- **On the map:** a talk; two evening bouts out in the open (the colony's own, one a day, at the drills' hours when both are
  free and the weather allows); then the best spare blade carried over from the stores by the fighter and set at the pupil's
  feet (the play-out engine's hand-over), and taken up by them (Quiet Wonders' sparkles, a message). Without play-outs: they
  practise their own way and the blade is taken from the stores.
- **Pay-off:** a blade in hand; practice at fighting (the bouts', and 300 and 150 instead of mood); a mentorship in fighting
  up close; the pupil's good opinion (+12); the shared memory of the first blade; friends. A fight between them ends it.
- **How often:** every summer in a colony with someone unarmed and a spare blade in store (raids leave plenty); any time in the
  player's jungle (Cait, Melee 13, or McCoy, 10, and Yun or Gill, Melee 4 and 2, if unarmed).

**S4. Handing over the kitchen** (`Rimfolk_R12L_Arc_Kitchen`; cooking, the old)
- **Gaps:** cooking (two stories), the old (one story).
- **When:** an old cook (fifty or more, Cooking 6, cooking for the colony) and a younger one who cooks too and knows three
  levels less (5 at most), liked one way and not ill-disposed either way; a plain meal the younger can cook.
- **On the map:** a talk; a lesson at the stove at the old cook's side (the play-out engine's); once the younger has practised
  (or after twelve days at most), a bill for the supper (the plainest meal, one for each of the colony, four to eight), first
  at the stove, for the younger; once they have cooked half of it at least, a supper for everyone at the table (the feast
  engine: the colony's meals eaten).
- **Pay-off:** the meals and the supper; practice at cooking (the lesson's, 300 and 150 instead of mood); a mentorship in
  cooking; the younger's good opinion (+10); friends. The game's own risk of a young cook's food stays the game's.
- **How often:** whenever an old cook and a younger cook are at home; not in the player's save yet (McCoy cooks at 5).

**S5. The winter carving** (`Rimfolk_R12L_Arc_Carving`; art and its shared memory, the teens first, the winter)
- **Gaps:** art's shared memory (none), the winter (two stories), the teens.
- **When:** winter, or any time on land with no seasons; an artist (Artistic 6, or 4 and keen, at art for the colony) with a
  bench and stuff for a small piece, and someone with little art (3 at most, four levels less) who can learn it (a teen first),
  liked one way and not ill-disposed either way.
- **On the map:** a talk; the smallest piece the colony's benches make set first on the bench for the artist, in the cheapest
  stuff in store, and the younger at their side for a few hours (the play-out engine's lesson); once the piece is made (Quiet
  Wonders' building dust where it stands) or the younger has watched enough, it ends.
- **Pay-off:** a piece of art; practice at art (the lesson's, 300 and 200 instead of mood); a mentorship in art; the younger's
  good opinion (+10); the shared memory of the evenings at the bench; friends.
- **How often:** every winter with an artist and someone without art; any time in the player's jungle (Gill, Art 10, or
  McCoy, 7, and Cait or Myst, Art 1).

## Wishes

None comes on its own (no triggers): each takes a share of the wish roll (about one every nine to twelve days a colonist).

**W1. Taught to fight** (`Rimfolk_R12L_Wish_Taught`; fighting up close, the teens)
- **When:** a teen who can fight, and the colony's best up close who isn't a teen (Melee 6, three levels better), no ill
  between them, never rivals, not already the one an open wish is about.
- **Promised:** round 9's bout: an evening bout in the open when both are free and the weather allows (pulled blows, one in
  twenty-five landing for real through the shared budget). **Granted:** when it is had; the fighter takes the teen on to teach
  (a mentorship), and the teen thinks well of them (+8). Practice at fighting (the bout's, and 200 instead of mood).
- **How often:** within a season of a teen in the colony; none in the player's save yet.

**W2. Out on the hunt** (`Rimfolk_R12L_Wish_HuntAlong`; the hunt, the teens)
- **When:** a teen who can fight and could hunt and doesn't yet, a hunter of the colony's (Shooting 6, three levels better,
  armed for it) not already asked of, and safe game near the colony.
- **Promised:** a head of safe game marked for the hunt, and a few hours at the hunter's side in the daytime (the play-out
  engine's lesson, 140 practice an hour); without play-outs, the hunter shows them there and then. **Granted:** when it took
  place; the teen's good opinion of the hunter (+8), practice at shooting (200 instead of mood).
- **How often:** as W1, wherever there is game.

**W3. Stone worth carving** (`Rimfolk_R12L_Wish_FineStone`; mining, art, the hills)
- **When:** an artist at art (Artistic 4, or 2 and keen) with an art bench, someone at home who mines, and a vein near the
  colony (four to ten cells of one kind together, within 60 cells, reachable, with open ground beside it) of rock or ore whose
  stuff makes a finer piece than plain rock (beauty 1.25 or more, stone or metal).
- **Promised (or done by themselves):** the vein marked for the game's own mining, Quiet Wonders' dust. **Granted:** two in
  three of its cells dug out. Practice at art (250) and a 5% chance of an inspiration of creativity.
- **Pay-off:** the jade, gold, silver or marble (or a mod's) in store.
- **How often:** on maps where such a vein shows near the colony, whenever an artist and a miner are at home.

**W4. A seat by the water** (`Rimfolk_R12L_Wish_WaterSeat`; the old, the coast, lakes and rivers)
- **When:** an old one at home, water within 40 cells of the colony's middle with open ground on its bank under the sky and no
  seat by it, and a seat the colony can build (round 11's choice).
- **Promised (or done by themselves):** the seat marked on the bank facing the water, for the colony's builders; Quiet Wonders'
  dust. **Granted:** when it stands (its building dust); a share of recreation instead of mood. Watched: a lasting wish.
- **Pay-off:** a seat by the water that stays.
- **How often:** in any colony with an old one and water near (the player's river, about 40 cells out, is at the edge of it).

**W5. Out after game once more** (`Rimfolk_R12L_Wish_OnceMore`; the old, the hunt)
- **When:** an old one who could shoot (Shooting 6) or hunted much (ten kills), doesn't hunt now, can hunt and is armed for
  it, and safe game near the colony.
- **Promised:** a hunting party of the play-out engine with them first and one more of the colony's hunters, in the daytime
  (the game's own hunting; a head that can turn named when it is marked, through the shared budget). **Granted:** when it took
  place; practice at shooting (250 instead of mood).
- **Pay-off:** the meat; the old one's eye kept in (and the clean shot's quirk now and then).
- **How often:** in the player's save Yun (53, Shooting 6) if not hunting and armed.

**W6. Blades for those with none** (`Rimfolk_R12L_Wish_Blades`; fighting up close, the old)
- **When:** an old fighter (fifty or more, Melee 6), people at home who can fight with nothing in hand, fewer spare blades in
  the stores than them, and a melee weapon one of the colony's benches makes now with the stuff in store.
- **Promised (or done by themselves):** a bill for one or two of the cheapest melee weapon the benches make, first on the
  bench, in the cheapest stuff in store (the recipe's fresh and rotten settings kept). **Granted:** once that many more are in
  the colony; the elder shows one of those with nothing to hold (a teen first) how to use one (the play-out engine's lesson).
  Practice (120) and trust instead of mood.
- **Pay-off:** weapons in store, a lesson.
- **How often:** in the player's save McCoy (50, Melee 10), whenever some go about unarmed and the stores have no spare blade.

## Life goals

Each marks its skill when reached (`GoalRewardMath.SkillFor`): it never slips and comes a little faster, and someone younger
with the passion learns at their side.

**G1. Keep my hand in** (`Rimfolk_R12L_Asp_HandIn`; fighting up close, the old): an old one who can fight with Melee 6 to 11;
Melee 12, two levels more (`R12LAspWorker_HandIn`, the skill worker). Sparked by giving a blade (S3) or showing the guard (M1).
For the old the mark is the point: the years take nothing off it. In the player's save McCoy (Melee 10).

**G2. Cook for the whole colony** (`Rimfolk_R12L_Asp_YoungCook`; cooking, the teens): a teen; Cooking 6, three levels more.
Sparked by cooking the supper (S4).

**G3. Game of my own** (`Rimfolk_R12L_Asp_FirstGame`; the hunt, the teens): a teen who can fight; five kills of their own (the
game's record; marks shooting). Sparked by the hunt alongside (W2) or the tracks (M2). Not where the faith forbids hunting.

## Ambitions

Each raises a short cup as its scene and keeps its day on the calendar; pitched at the meeting by someone with the passion.

**A1. Everyone able to hold their own** (`Rimfolk_R12L_Amb_EveryoneGuard`; fighting up close, the teens): everyone who can
fight, the teens with the grown, at Melee 4 (`R12LGoal_SkillFloor`; three such people at least, someone below). **Reached:**
the colony's best up close takes on the one with most to learn (round 11's student). The player's save: Gill (Melee 2).

**A2. Carved from our own rock** (`Rimfolk_R12L_Amb_OwnStone`; mining, art, the hills): two pieces of art made of the land's
own stone while it runs (`R12LGoal_LandStoneArt`: the blocks of the tile's own rocks). **Reached:** the colony's best artist is
set to make the biggest piece its benches and stores allow (round 11's hall piece).

**A3. The land's own larder** (`Rimfolk_R12L_Amb_LandLarder`; the hunt, cooking, the land): meat of three kinds of the land's
own game in store at once, ten or more of each (`R12LGoal_LandMeats`; someone who hunts, three such kinds on the land now).
**Reached:** the colony's best cook is set to put two batches up as food that keeps (`R12LEffect_KeepingBill`). The player's
jungle has its tapirs, lemurs, cassowaries, tortoises and kiwis.

## Moments between people

Each between a grown one keen on the work (the passion) and a teen (under twenty in human years and no longer a child, the
moment's own role), near each other at a waking hour, as a share of the day's draw; the teen learns from it.

**M1. How to stand** (`Rimfolk_R12L_Soc_Guard`; fighting up close, the teens): out in the open, a fighter shows a teen the
stance and the guard. Practice at fighting (250, and 60 each instead of mood), a little opinion, friends, and the shared memory
of the first blade.

**M2. Reading the tracks** (`Rimfolk_R12L_Soc_Tracks`; the hunt, the teens): out in the open, a hunter shows a teen the tracks
and the wind. Practice at shooting (200), a little opinion, friends.

**M3. A carving by the fire** (`Rimfolk_R12L_Soc_Whittle`; art, the teens): of an evening, an artist shows a teen how to carve.
Practice at art (200), a little opinion, friends, and the shared memory of the evenings at the bench.

## Shared memories

**R1. The first blade** (`Rimfolk_R12L_Mem_Guard`; fighting up close): from M1 and the end of S3. **R2. The evenings at the
bench** (`Rimfolk_R12L_Mem_Carving`; art): from M3 and the end of S5. Each with its talk (`Rimfolk_R12L_TL_*`: the opening, the
reply and the close, in every voice), fading in 150 days.

## Quirks

**Q1. Practises with a blade at dawn** (`Rimfolk_R12L_Quirk_Guard`; fighting up close, the ages' lines): picked up after M1,
S3, W1, round 8's sparring or round 9's bout (6% within three days), for 200 days, passed on to those close; its knack a blow
slipped a little more often (dodge +2%, +3% deep-rooted).

**Q2. Waits for the clean shot** (`Rimfolk_R12L_Quirk_CleanShot`; the hunt, the old): fifty or more, from hunting itself (the
more they hunt, the likelier) and after W5; for 300 days; its knack a shot that hits a little more often (accuracy +1%,
+1.5% deep-rooted).

## Files

- `Defs/ArcDefs/Rimfolk_Round12_Lives_Arcs.xml` (the stories and their five talks), `Defs/WishDefs/Rimfolk_Round12_Lives_Wishes.xml`,
  `Defs/AspirationDefs/Rimfolk_Round12_Lives_Aspirations.xml`, `Defs/AmbitionDefs/Rimfolk_Round12_Lives_Ambitions.xml`,
  `Defs/SocialEventDefs/Rimfolk_Round12_Lives_SocialEvents.xml`, `Defs/SharedMemoryDefs/Rimfolk_Round12_Lives_Memories.xml`,
  `Defs/FlavorPoolDefs/Rimfolk_Round12_Lives_Talk_Memories.xml`, `Defs/QuirkDefs/Rimfolk_Round12_Lives_Quirks.xml`,
  `Defs/HediffDefs/Rimfolk_Round12_Lives_Knacks.xml`, `Defs/ThoughtDefs/Rimfolk_Round12_Lives_Thoughts.xml`.
- `Languages/English/Keyed/Rimfolk_Round12_Lives.xml` (`CC_R12L_*`, and the life goals' sparks in words).
- `Source/ColonyCouncil/Arcs/Round12Lives.cs` (classes `R12L*`: five story workers, six wish workers, a life goal's worker, three
  ambitions' goals, one effect), `Source/ColonyCouncil/Arcs/Round12LivesMath.cs` (`R12LMath`, linked in `Tools/Tests/Tests.csproj`),
  the test `Tools/Tests/Round12LivesTests.cs`, this page.
- Shared files touched: `Tools/Tests/Program.cs` (the test appended), `Tools/Tests/Tests.csproj` (the math linked),
  `Tools/Tests/ArcTests.cs` (the story tags list: the seven land tags the two stories' lines are told by, appended),
  `Tools/lives_coverage.py` (the second role's ages and the lands a worker or a line reads), `docs/review-lives-2.md` (its
  measured part rewritten by the tool), `docs/balance-report.md` (rewritten by the simulator). No `Sched` offset, no saved
  collection, no Almanac keyword changed, no new play-out kind.

## Not tried in the game

None of it has run in the game; every check and test passed. Worth watching in play:
- The rock face: which face is marked (ore first, never a wall of a home in the hill) and that the miners dig it; the lesson
  at the face.
- The lean months: which game is marked on the jungle map (a tapir or a cassowary), and which recipe the bill picks from the
  player's mods (pemmican, Alpha Bees' preserved meat, survival meals); a batch put up.
- The blade: the bouts with a pupil, the hand-over from the stores (the giver's walk), and the pupil taking it up; a pupil who
  had a gun in hand isn't chosen.
- The kitchen: the supper's bill for the younger cook, their cooking record, and the supper at the table.
- The carving: the small piece's bill for the artist and the lesson beside them; the end by the piece or by the watching.
- The wishes: a teen's bout and the mentorship after; the hunt alongside (the lesson follows the hunter out); the fine vein on
  the player's map (which ores show near the colony); the seat on the river bank at the edge of the reach; the elder's hunting
  party; the blades' bill and the lesson after.
- The ambitions' goals: the floor of fighting up close with the teens, the land's own stone in a piece of art, the land's meat
  kinds in store.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

Nothing here needs a mod the player hasn't enabled: Melee Weapons For All Post-Medieval Tech Levels (the blade, the blades),
Alpha Bees' preserved meat and Vanilla Cooking Expanded's meals (the larder, the supper), Alpha Props' and Vanilla Furniture's
benches (the seat by the water), Vanilla Animals Expanded's, Alpha Animals' and ReGrowth's game (the hunts) are all active and
come in on their own. Of the subscribed mods that are off, the one that would add most is **Medieval Overhaul**
(https://steamcommunity.com/sharedfiles/filedetails/?id=3219596926; dried and smoked meat and fish by its racks, food that keeps
for the lean months), but it is catalogued for 1.4 to 1.6 only and is a large overhaul, so it is not suggested for 1.7.
**Medieval Total Rim: Animals** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; 1.6 and 1.7, needs its Core),
named by round 11, would add game of the forests for the hunts.
