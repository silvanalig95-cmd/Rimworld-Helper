# Content round 11: the people (2 December 2026)

The player's word of 2 December 2026: "do another large content expansion & review & improvement", then "you can just keep
going until i have no tokens", after the earlier ask for more content in the existing categories, "except maybe decrees,
since too many makes it confusing". This is the part of the round for the colony's people (prefix `R11P`): nineteen pieces,
all inside the frames there are. Four personal stories (`ArcDef`), four wishes (`WishDef`), three life goals
(`AspirationDef`), three ambitions (`AmbitionDef`), three callers at the gate and two dreams that change something
(`DreamDef`). No decree, no happening of the gods, and no new moments between people, shared memories or quirks this round.

What makes this round different from rounds 8 and 9:

- **A reward in the game, not a mood.** The balance pass of 0.370.0 brought Rimfolk's good moods back to their targets
  (`docs/balance-report.md`, kept by `Tools/Tests/MoodBalanceTests.cs`). So every piece pays off in the game itself: a bed of
  the kitchen's own and its first crop, an animal trained and following its hunter, a seat that stands, a prisoner who joins
  and a friendship with them, a floor laid, a friend made, food brought in, a carving in a friend's hands, a skill marked, a
  new field, a student taken on, a piece of art set on the bench, goods and goodwill at the gate. The memories they leave are
  practice instead of mood (`RewardInstead`), or a mood of 2 for three days at most (the seat built, the path laid); the ones
  about someone keep their opinion, which is what changes who works and talks with whom. `Round11PeopleTests` holds every
  memory of the round to that.
- **Triggers that really come.** Each piece's trigger holds in an ordinary colony for long stretches of the year, not once in
  years (the review of rounds 8 to 10, `docs/review-rounds-8-to-10.md`, found pieces waiting on a season's rare character).
  How often each can come is under each piece; the player's newest save (Eastern Menistan: five colonists, a hot jungle, day
  25) was read for what the triggers read.

What every piece keeps to, as rounds 8 and 9 did:
- **The frames there are.** No new system, window, setting, saved collection or `Sched` offset. A story keeps what it needs
  in its `key`, `tag`, `name` and `other`; a wish in its `subjectKey`, `subjectLabel`, `baseline` and `targetValue`.
- **On the map, with a real effect.** `Tools/lives_impact_audit.py` shows none of the stories, wishes, life goals or ambitions
  with a problem (stories ending in something the game keeps 56 to 60, life goals marking a skill 60 to 63, ambitions setting
  something going 79 to 82); `Tools/visitors_impact_audit.py` reads the callers' eleven answers as none flavour-only, thin or
  empty; `Tools/impact_audit.py --filter R11P` finds none (the two "send them on" are the usual dominated refusals).
- **Text.** Stories, wishes, life goals and ambitions keep the flavour style (the player's 20 November 2026 rule), true to the
  map; the callers' cards, messages, dreams, memories and the reasons on a wish are plain. No line is said aloud this round.
- **Every age.** Every story, wish, life goal and ambition has lines tagged `[tribal]`, `[medieval]`, `[industrial]` and
  `[spacer]`; the dreams `[lowtech]` and `[!lowtech]`; the callers open in every age's form and come from a people of about
  the colony's age. What is sown, sat on, carved or laid is whatever the colony can make, so it takes the form of the age.
- **The full mod pool.** Nothing is picked by a fixed name where a mod could add more: the kitchen bed's crop is any food crop
  of the game's or a mod's the colony may sow now (Vanilla Plants Expanded's and Vanilla Cooking Expanded's vegetables first,
  as vegetables; the player's save grows `VCE_Eggplant` and `VCE_Sugarcane`); the hound is any of the colony's animals that can
  learn to go when sent (a dog, a wolf, Vanilla Animals Expanded's and Alpha Animals' beasts; never a Pokémon); the seat is any
  thing to sit on the colony can build, a bench first (Alpha Props' park benches, Vanilla Furniture's); the floor is the soft
  ground's own choice of a floor the colony can build and pay for (MoreFloors' too); the wild crop is any plant the game
  harvests for food that nobody sowed (the game's berries and agave, Wild Crops' and Vanilla Plants Expanded's wild plants);
  the carving is the colony's age's small art (`@Carving`, `@SmallArt`); the stonemason's blocks are the land's own rock,
  whatever it is (Geological Landforms' and Alpha Biomes' rocks too). `python3 Tools/poolcheck.py` is OK.
- **Quiet Wonders' effects.** What the round's own code shows: Quiet Wonders' dust where the kitchen bed and the new field are
  laid out and where the bed is ready, its building dust where the seat stands (`R9PLives.SetDown`), its sparkles round the
  hound taken in hand and the prisoner as they join (`R9PLives.Sparkle`); the game's own dust puff or heart when it shows
  nothing. Everything else plays out through the play-out engine (the hour with the newcomer, the carving made and carried, the
  evening sat out, the first lesson) and the game's own work (sowing, training, building, harvesting, chatting with prisoners).
- **The gods are unseen.** No piece names or means a god.
- **The colony is the family.** Nothing reads kin. The cook is chosen by the grower's opinion of them, the friend to sit with
  by `R9PLives.FondestOf`, the friend for a gift by opinion both ways, the hound by who the animal belongs to, the newcomer by
  days at the colony, the student by skill.
- **Harm.** Nobody is hurt by the round. The hunts the hound goes on are the game's own.
- **No countdowns** anywhere, and no em dashes.

## What there was, counted

Counted on 2 December 2026 from the defs, after round 9 and round 10's peoples (the skill a piece is about read from its
fields and the words of its label; the seasons and ages from its tagged lines):

| Frame | All | Thinnest that rounds 8 and 9 did not take | Seasons |
|---|---|---|---|
| Personal stories | 64 | growing none, building none of its own, the hunt beside an animal none, talk one (the weight of office) | spring none, summer one |
| Wishes | 154 | the way to the fields none, a newcomer none, what grows wild for food none (herbs only), a gift made by hand none | summer about ten of 154 |
| Life goals | 126 | on the skill worker: growing none for a grown-up, crafting none, animals none | - |
| Ambitions | 79 | the colony's depth (Goal_SkillDepth): growing, crafting and art none | - |
| Callers at the gate | 110 | art two (one of the later ages only), building one, talk with a reward of its own none | - |
| Dreams that change something | 79 of 313 | a wish for building in the open none, a gift none | - |

So the stories go to growing (and the spring), building (and the summer), the hunt beside an animal, and talk; the wishes to
the way to the fields, a newcomer, the wild crop of summer and a gift made by hand; the life goals to growing, crafting and
animals; the ambitions to the depth in growing, crafting and art; the callers to art, building (with the land's own stone)
and talk; the dreams to building in the open and a gift.

---

## Personal stories

Each takes a share of the colony's stories a year (`ArcMath.PerYear`) like every other, and can begin only while its trigger
holds.

**S1. The kitchen garden** (`Rimfolk_R11P_Arc_KitchenGarden`; growing, the spring, every age)
- **When:** in spring, or any time on land where it is always summer (the game's endless summer), while things grow outside;
  a grower (Plants 4, or 2 and keen) who grows for the colony, a cook (Cooking 3) the grower likes (opinion 5) and who doesn't
  dislike them, and a dozen cells of good ground by the colony's cooking bench (a stove, a campfire, a mod's).
- **On the map:** a talk about what the kitchen runs short of; a bed of about a dozen cells laid out just outside the kitchen's
  door (the colony's door to the outside nearest it when the kitchen is deep in the house), a growing zone of the colony's own
  sowing a food crop the colony may sow (a vegetable it doesn't grow yet first, the quickest), with Quiet Wonders' dust; the
  colony's growers sow it (the stage waits for half the bed sown); the stage waits for a third of it ripe, or for it brought in
  once nearly grown.
- **Pay-off:** the bed stays (a field by the kitchen) and its crop comes in; practice at growing for the grower (400), at
  cooking for the cook (300) and the cook's good opinion of them (+10), the two friends in the social web, sometimes a passion.
- **How often:** every spring in most colonies with a grower and a cook who get on (about one in five days of the year in a
  temperate land, any day on endless-summer land). The player's save has a grower, a cook, an electric stove and four fields
  of Vanilla Cooking Expanded's crops.
- **Not a duplicate of:** a field of a crop from home (a wish), the healing garden (an ambition), new fields (an ambition of
  sowing), the new field of this round's growers' ambition.

**S2. A hound for the hunt** (`Rimfolk_R11P_Arc_Hound`; the hunt, animals, every age)
- **When:** a grown hunter of the colony's (Shooting 4, does hunting, can fight) and one of the colony's animals that can learn
  to go when sent (the game's own Release) and doesn't know it yet, with no master but the hunter and no bond to anyone else.
- **On the map:** the hunter takes it as their own as the story begins: its master when it has none, its training set for
  obedience and to go when sent (the game's own training tab, its steps before it too; the colony's handlers train it), and to
  follow them out to the fields and the hunt (the game's own setting); Quiet Wonders' sparkles round it. It learns to come,
  then to go; two kills on the hunt after that (the game's own record).
- **Pay-off:** an animal trained, mastered and going out with its hunter; practice at animals for the hunter (400); a bond one
  time in four (the game's own).
- **How often:** whenever the colony keeps such an animal and has a hunter: most colonies with a dog, a wolf or a mod's beast.
  In the player's save, the colony's mandrill has no master and the colony's best shot hunts.
- **Not a duplicate of:** a companion (an animal following its master, a bond), the stray (a wild one tamed), the first hunt
  (taught by a hunter), an animal that knows everything (a life goal).

**S3. A seat outside** (`Rimfolk_R11P_Arc_Seat`; building, the summer, every age)
- **When:** in summer, or any time on endless-summer land; a builder (Construction 5, here ten days) who builds for the colony,
  someone at home they like, nothing to sit on outside near the middle of the colony, and a seat the colony can build now.
- **On the map:** a talk about where it should go; a seat marked out in the open where people stand about (near the play-outs'
  own open spot), something to sit on the colony can build, a bench first, of the cheapest stuff it has enough of, for the
  colony's own builders; once it stands, Quiet Wonders' building dust and an evening sat out together in the open.
- **Pay-off:** the seat stays; practice is the builders' own; a small mood (2, three days) and the two friends.
- **How often:** every summer in most colonies until they have a seat outside (about one day in four of the year in a
  temperate land). The player's save has three builders and no outdoor seat near the middle (its stools are at its tables).
- **Not a duplicate of:** the old tree's stool (an event's answer), a garden seat (a wish for a building), a summer evening
  (a moment).

**S4. Talked round** (`Rimfolk_R11P_Arc_TalkedRound`; talk, every age)
- **When:** a grown warden of the colony's who talks well (Social 5, or 3 and keen) and a prisoner the colony means to win over
  (the game's recruiting or wearing down of resistance set for them), with resistance left.
- **On the map:** the first two visits are the game's own warden's chats (its record); after them a share of the prisoner's
  resistance comes off (three tenths, at least two); the stage then waits for them to join, by the game's own recruiting.
- **Pay-off:** a recruit sooner; once they join, practice at talk for the warden (400), the newcomer's good opinion of them
  (+15) and the two friends in the social web (10). Dead, released, escaped or no longer to be won over, it ends there.
- **How often:** whenever a prisoner is held for recruiting, which in most games follows most raids that leave someone down.
- **Not a duplicate of:** somewhere to belong (the newcomer's own story after joining), a voice that wins people over (a life
  goal of a count), someone joining the colony (a wish).

## Wishes

**W1. A path to the fields** (`Rimfolk_R11P_Wish_Path`; building in the open, the wet lands)
- **When:** someone who grows for the colony, and the way from the colony's door nearest its biggest field to the field is ten
  to fifty cells with eight or more cells of bare ground on it, and the colony can build and pay for a floor over it.
- **Promised (or done by themselves):** a floor is marked over each bare cell of that way (stone first, the cheapest: the soft
  ground's own choice), for the colony's builders. **Granted:** once four in five of those cells have a floor; a mood of 2
  for three days. Petitions are allowed.
- **Pay-off:** a floor on the way the colony's people walk every day (faster walking, no mud).
- **How often:** its trigger holds most of the year once a colony has a field outside its walls.
- **Not a duplicate of:** the soft ground at the door (an event), a roof over the way to the table (a wish).

**W2. An hour with the newcomer** (`Rimfolk_R11P_Wish_ShowRound`; talk)
- **When:** someone here a month or more who talks well enough (Social 4, or keen), and someone who came to the colony in the
  last six days, not already their friend.
- **Promised:** they go and find the newcomer in the daytime and spend an hour with them (a visit of the play-out engine).
  With answers not played out, the hour is had there and then. **Granted:** when it happened.
- **Pay-off:** the two friends in the social web (8), the newcomer's good opinion of them (+10), practice at talk (300).
- **How often:** within six days of every newcomer: several times a year in most games.
- **Not a duplicate of:** somewhere to belong (a story), the welcome evening (an answer), a familiar face at the gate (a caller).

**W3. Fruit from the wild** (`Rimfolk_R11P_Wish_WildFruit`; growing, cooking, the summer and autumn, what grows wild)
- **When:** summer or autumn (or endless summer), six or more ripe wild plants near the colony that bear something people eat
  (never a tree for timber, never a drug or medicine), and someone who grows or cooks for the colony or loves growing.
- **Promised (or done by themselves):** each is marked for the game's own harvest. **Granted:** when two in three are in and
  the colony's hands brought in half as many harvests since (gone with nobody bringing them in, it is let go without blame).
- **Pay-off:** the food in store; practice at growing (300).
- **How often:** most summers on land with berry bushes, agave or a mod's wild crops; the player's save has twelve berry
  bushes.
- **Not a duplicate of:** the wild herbs gathered (medicine), the harvest before the frost (the fields), a seed from the wild.

**W4. Something made for a friend** (`Rimfolk_R11P_Wish_Gift`; art)
- **When:** an artist (Artistic 4, or 2 and keen) who works at art, a bench that makes art, and a friend they think a lot of
  (opinion 20, and no ill back) with a bedroom of their own with no art in it.
- **Promised:** they go to the bench, make a small piece (a carving of the colony's age, its quality from their hand) and carry
  it over (the play-out engine's making and giving). **Granted:** once a piece signed by them, made since, is in the colony.
- **Pay-off:** a work of art for the friend's room; practice at art (350).
- **How often:** its trigger holds for most colonies with an art bench until every friend's room has art.
- **Not a duplicate of:** art for their bedroom (the friend's own wish), an old debt (a story of repaying), an unexpected gift
  (the giving day).

## Life goals

**G1. A grower people come to** (`Rimfolk_R11P_Asp_Grower`): a passion for growing; Plants 10, three levels more; sparked by
the kitchen bed grown (S1). *Not a duplicate of:* a green thumb (a count of harvests), the reeve's seat.

**G2. Hands that can make anything** (`Rimfolk_R11P_Asp_Maker`): a passion for crafting; Crafting 10, three levels more;
sparked by the coat made for someone (round 9's S1). *Not a duplicate of:* a maker's hands (a count), two masterworks.

**G3. A way with animals** (`Rimfolk_R11P_Asp_WayWithAnimals`): a passion for animals; Animals 10, three levels more; sparked by
hunting with the hound (S2). *Not a duplicate of:* a tamer's patience (a count), an animal that knows everything, a great beast.

Each marks its skill when reached (`GoalRewardMath.SkillFor`): it never slips and comes a little faster, and someone younger
with the passion learns at their side. A year or two of work for someone with the passion.

## Ambitions

Each counts the colony's depth in a skill (`Goal_SkillDepth`: two of its grown people at 8 or more), raises a short cup as its
scene, keeps its day on the calendar, and ends with something the colony keeps, set going by the round's own effect.

**A1. Growers for the fields** (`Rimfolk_R11P_Amb_Growers`): two at Plants 8. **Reached:** a new field of 24 cells laid out
beside the colony's fields for the food crop it grows most (`R11PEffect_NewField`, the planning helper's own ground), for the
growers to sow. *Not a duplicate of:* new fields (a count of sowing), the winter cache, a greenhouse.

**A2. Makers at the benches** (`Rimfolk_R11P_Amb_Makers`): two at Crafting 8. **Reached:** the colony's best maker takes on as
a student the grown one with most to learn who can (a passion first): a real mentorship in the social web, and the first
lesson at their side on the map (`R11PEffect_TakeStudent`). *Not a duplicate of:* the makers' month and busy benches (counts),
nobody is the only one (medicine and cooking).

**A3. Artists for the hall** (`Rimfolk_R11P_Amb_Artists`): two at Artistic 8. **Reached:** a bill, first on the bench, for the
biggest piece of art one of the colony's benches makes that it can pay for in one stuff in store, for its best artist
(`R11PEffect_HallArt`; the game's own work, the stuff its own). *Not a duplicate of:* a gallery (pieces in shared rooms), a
masterwork, the finer things.

How often: pitched at the meeting by someone with the passion; the player's save is near A2 (crafting 9 and 6) and A3 (art 10
and 7).

## Dreams that change something

Fields as in `Council_Dreams.xml`; first person, plain, every voice, `[lowtech]` and `[!lowtech]` forms.

**D1. The mud** (`Rimfolk_R11P_Dream_Mud`; a passion for growing): the wish for a path to the fields (W1). *Not a duplicate
of:* the dreams of the rows and the sowing (practice).

**D2. A gift** (`Rimfolk_R11P_Dream_Gift`; a passion for art): the wish to make a friend something (W4). *Not a duplicate of:*
the shape and the likeness (practice and inspiration).

Weight 0.3 among the dreams of those with the passion; the wish comes only when its trigger holds, as every wish-dream's does.

## Callers at the gate

Each told from data, from a people of about the colony's age, an ordinary share of the visitors' draw (0.65) and not seen
again for 45 days; silence sends them on; nobody is hurt.

**C1. A woodcarver** (`Rimfolk_Evt_R11P_Woodcarver`; land with 600 mm of rain or more, the forests and the jungle): a carving
from their pack for silver (90 to 170; `@Carving`, a good one, collected from beside them); a carving cut from forty of the
colony's logs (made by the visitor by the gate and fetched); a day with the colony's artist (half the price; a lesson at their
side, Artistic 1200); send them on.

**C2. A stonemason** (`Rimfolk_Evt_R11P_Stonemason`; hilly land, spring to autumn): sixty blocks of the land's own stone for
silver (70 to 120; `R11PEffect_LandBlocks`, brought to the gate as goods are); a day at the building work with the colony's
builder (half; Construction 1200); water and a meal (2 goodwill); send them on.

**C3. A letter-writer** (`Rimfolk_Evt_R11P_LetterWriter`; any land): a letter from the colony carried to their people's town for
silver (60 to 110; 5 goodwill with their people); a day with the colony's best speaker (half; Social 1200); send them on.

## Files

- `Defs/ArcDefs/Rimfolk_Round11_Lives_Arcs.xml` (the stories and their two talks), `Defs/WishDefs/Rimfolk_Round11_Lives_Wishes.xml`,
  `Defs/AspirationDefs/Rimfolk_Round11_Lives_Aspirations.xml`, `Defs/AmbitionDefs/Rimfolk_Round11_Lives_Ambitions.xml`,
  `Defs/ThoughtDefs/Rimfolk_Round11_Lives_Thoughts.xml`, `Defs/DreamDefs/Rimfolk_Round11_Dreams.xml`,
  `Defs/IncidentDefs/Rimfolk_Round11_Visitors_Callers.xml`.
- `Languages/English/Keyed/Rimfolk_Round11_People.xml` (`CC_R11P_*`, and the life goals' sparks in words).
- `Source/ColonyCouncil/Arcs/Round11People.cs` (classes `R11P*`: four story workers, the hound's effect, four wish workers, the
  callers' and ambitions' four effects), `Source/ColonyCouncil/Arcs/Round11PeopleMath.cs` (`R11PMath`, linked in
  `Tools/Tests/Tests.csproj`), the test `Tools/Tests/Round11PeopleTests.cs`, this page.
- Shared files touched, one entry each: `Tools/Tests/Program.cs` (the test appended), `Tools/Tests/Tests.csproj` (the math
  linked). No `Sched` offset, no saved collection (nothing for `Tools/save_estimate.py`), no Almanac keyword changed, no new
  play-out kind (nothing for `Tools/playout_audit.py`), no spoken pool (nothing for `ImmersionTests`), no new story tag
  (nothing for `ArcTests`).

## Not tried in the game

None of it has run in the game; every static check and test passed. Worth watching in play:
- The kitchen bed: where it is laid out (the kitchen's own door to the outside, else the colony's door to the outside nearest
  the stove), which crop it picks from the player's list (a Vanilla Cooking Expanded or Vanilla Plants Expanded vegetable not
  yet grown), and that the colony's growers sow it.
- The hound: which of the player's animals can learn the game's Release (Vanilla Animals Expanded's mandrill in the save), that
  the handlers train it, and that "follow on fieldwork" takes it out on the hunter's hunts.
- The seat: which seat is picked (Alpha Props' park bench, Vanilla Furniture's benches, else a stool) and where it is marked.
- Talked round: that the game's warden's chats count for the story's own warden (the record is theirs), and the share of
  resistance taken off.
- The path: the floor picked over the bare way and its cost, and the way found from the nearest door (it goes round walls).
- The gift: the carving made at the bench and carried over, and the wish met by its signature.
- The callers: the woodcarver's carving cut by the visitor by the gate, and the stonemason's blocks of the land's own rock.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

Nothing here needs a mod the player hasn't enabled: Alpha Props' park and stone benches and Vanilla Furniture's bench (the
seat), Vanilla Plants Expanded's and Vanilla Cooking Expanded's crops (the kitchen bed), Wild Crops' wild plants (the wild
crop), and Vanilla Animals Expanded's and Alpha Animals' beasts (the hound) are all active and come in on their own. Of the
subscribed mods that are off:
- **Medieval Total Rim: Animals** (https://steamcommunity.com/sharedfiles/filedetails/?id=3806262056; catalogued for 1.6 and
  1.7, needs Medieval Total Rim: Core, also off): hunting dogs (the alaunt, the greyhound, the saluki, the podengo, the gończy
  polski) that a hunter would take in hand for the hound for the hunt without a change.
- **Outland - Furniture & Decor** (https://steamcommunity.com/sharedfiles/filedetails/?id=2897435739; catalogued for 1.4 to
  1.7): a bench and a stone stool among its furniture, for the seat outside.
- Not suggested: **Rimsenal - Plants Pack** (3842797428) would add crops for the kitchen bed, but it is catalogued for 1.7
  only and its crops are of a spacer world; the active mods already give the bed plenty.
