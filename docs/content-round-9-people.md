# Content round 9: the people (2 December 2026)

The player's word of 2 December 2026: "do another large content expansion & review & improvement", after the earlier ask
for more content in the existing categories, "except maybe decrees, since too many makes it confusing". This is the part of
the round for the colony's people (prefix `R9P`): thirty-nine pieces, all inside the frames there are. Four personal
stories (`ArcDef`), five wishes (`WishDef`), three life goals (`AspirationDef`), three ambitions (`AmbitionDef`), four
moments between people (`SocialEventDef`), three shared memories (`SharedMemoryDef`, with their talk), three quirks
(`QuirkDef`, with their journal lines, a dream each and a word over the head), five dreams that change something
(`DreamDef`), three callers at the gate, three encounters and two missions. No decree.

What every piece keeps to:
- **The frames there are.** No new system, window, setting, saved collection or `Sched` offset. What a story or a wish
  needs to remember it keeps in the fields they already save (a story's `key` and `tag`, a wish's `subjectKey`,
  `baseline` and `targetValue`); the evening bout is kept for one game only (`R4LGameCache`), as the bouts themselves are
  not saved either. The callers, encounters and missions are told from data on the workers there are.
- **On the map, with a real effect.** Every story ends in something the game keeps (a coat worn, a friendship in the social
  web, a passion, a gathering, research moved on); every wish's promise sets something going that the player sees (a bout
  in the open, a lesson at the doctor's side, the herd walked home, meals carried out to the fields, a walk out to the
  ruins); every life goal marks its skill when reached; every ambition plays its scene when reached; every moment teaches a
  little or leaves a memory; every one of the five dreams gives practice or a wish; every caller has two answers or more
  that play out on the map; every encounter teaches what it shows; every mission pays. `python3 Tools/lives_impact_audit.py`
  shows none of them with a problem; `Tools/visitors_impact_audit.py` reads every caller's answers as items, skill,
  goodwill or work on the map, and both priced sales inside the fair range; `Tools/world_impact_audit.py` counts the two
  missions and the three encounters with a real gain; `Tools/impact_audit.py --filter R9P` finds no answer flavour-only,
  thin or empty (the refusals "Send them on" are the usual dominated ones).
- **Text.** Stories, wishes, life goals and ambitions keep the flavour style (the player's 20 November 2026 rule), true to
  the map; moments, memories and their talk, quirks, dreams, the words over the head, the callers' cards, encounters,
  missions, messages and the reasons on a wish are plain. Lines said aloud are one sentence.
- **Every age.** Every story, wish, ambition and moment has lines tagged `[tribal]`, `[medieval]`, `[industrial]` and
  `[spacer]` (the wishes had only 4 medieval and 1 industrial before round 8; every one of these five has both); the
  callers open in every age's form and come from a people of about the colony's age; the coat is whatever the colony's own
  benches can make, so it takes the form of the age by itself.
- **The full mod pool.** Nothing is picked by a fixed name where a mod could add more: the coat is any recipe of any of the
  colony's benches whose garment covers the body, keeps out the cold and is not armour; the illness is any the game tends
  and builds immunity to; the piece for the hall is whatever the artist makes; the ruins are anything of no one's whose name
  says it is from the old days (the game's ancient remains, a mod's ruins); the predators near the herd are any of the
  land's; the camel driver's young camel is Vanilla Animals Expanded's (`AEXP_Camel`, active) with the game's dromedary as
  the fallback. `python3 Tools/poolcheck.py` is OK.
- **The living land.** The year in a book reads the climate's own character of the season (`LandClimate.SeasonNow`: a wet,
  dry, warm, cold, snowy or snowless season has lines of its own); the herd is brought in when one of the land's hunters is
  near.
- **Quiet Wonders' effects.** What the round shows on the map by its own code uses Quiet Wonders' effects through
  `QuietWondersFx` (sparkles round the one who puts the new coat on, its building dust where the piece is set up in the
  hall), with the game's own heart or dust puff when Quiet Wonders shows nothing. Everything else plays out through the
  play-out engine, the drills' bouts and the frames' own effects.
- **The gods are unseen.** No piece names or means a god.
- **The colony is the family.** Nothing reads kin. Whom a story leans on is chosen by how the two feel about each other
  (`R9PLives.FondestOf`), the one to ask about the years before by their days at the colony, the bout's partner and the
  doctor by skill and opinion, never by blood.
- **Harm.** One piece can hurt: the evening bout. It is the colony's own bout (`Harm/DrillBouts.cs`, the form "spar", as the
  sparring story's is): pulled blows that only show, one in twenty-five landing for real, through the shared budget
  (`HarmKinds.Drills`, `HarmSixMath.SparBlowChance`), shown by the hurt one's word, the other's apology and a mark over them,
  tended by the game's own doctor. Only with answers played out on the map, in the evening, in weather fit to be out. The
  herd and the hunt are the game's own work.
- **No countdowns** anywhere, and no em dashes.

## What there was, counted

Counted on 2 December 2026 from the defs, after round 8 (the skill a piece is about read from its fields and the words of
its label and summary; the seasons and lands from its lines; a rough reading, but the gaps are plain):

| Frame | All | Thinnest that round 8 did not take | Seasons and lands |
|---|---|---|---|
| Personal stories | 60 | doctoring 3, art 4, crafting 5, study 6 | autumn 1, rain 2; one river |
| Wishes | 148 | fighting up close 2, mining 3, the hunt 5, doctoring 7 | autumn 5; desert, coast and lake one each |
| Life goals | 117 | talk 2, building 2, art 3 | summer 1; mountains 2 |
| Ambitions | 76 | the hunt 5, talk 6, the benches 8 | summer 2, rain 2; no land |
| Moments between people | 149 | doctoring 3, building at its own work none, a song none | spring 1 |
| Shared memories | 50 | art none, talk none (the song), a gift made none | spring 1 |
| Quirks | 78 | building none, the tailor's eye none, the bedside's words none | |
| Dreams that change something | 77 of 305 | practice dreamt at doctoring, talk, art or crafting: none | autumn 1 |
| Callers at the gate | 35 | doctoring 1, the clothes' maker none | none of the desert or the jungle; none of the autumn |
| Encounters | 296 | building none, a hurt colonist none | tundra 4, lakes and rivers few |
| Missions | 119 | no hands mission for growers | winter 4 |

So this part's pieces go to doctoring, art, crafting and study in the stories; fighting up close, doctoring, the herd, the
autumn and the old ruins in the wishes; building, talk and art in the life goals; the hunt, talk and the benches in the
ambitions; building, the bedside, a song and the spring in the moments; the desert, the jungle and the autumn in the
callers; the cold lands, a hurt colonist and the water's edge in the encounters; growers and the cold months in the
missions.

---

## Personal stories

**S1. A coat for the winter** (`Rimfolk_R9P_Arc_WinterCoat`; crafting, autumn, every age)
- **When:** autumn on land with a real winter, someone grown who tailors (Crafting 5 or more), and someone at home they
  like (opinion 10 or more) with nothing warm over their clothes and not dressed for the cold; the colony can make a coat
  for them now (a recipe at a bench, the stuff in store).
- **On the map:** they measure them up (a talk), a bill for the warmest coat the benches can make is set first at the bench
  for the tailor, the game's own tailoring makes it, and the other walks over and puts it on (the game's own job, asked
  again hour by hour while they are free); Quiet Wonders' sparkles round them when they wear it.
- **Ends:** "warm for the winter": the tailor's good memory, the other's opinion of them, friends, and the shared memory of
  the coat (R3). Made but never worn, it ends saying so.
- **Not a duplicate of:** clothes warm enough (a wish for oneself), gloves for the cold, the apprentice's masterwork.

**S2. Nursed through** (`Rimfolk_R9P_Arc_Nursed`; doctoring, every age)
- **When:** someone grown who doctors (Medicine 4 or more) and someone at home either of them likes, laid low by an
  illness the body has to fight off (any the game tends and builds immunity to, a mod's too).
- **On the map:** the game's tending, night after night, until the illness is gone; a talk once they're up; then the
  doctor goes and sits with them an hour (a visit of the play-out engine).
- **Ends:** "seen through it": a good memory for both, the patient's opinion of the doctor, friends, sometimes a passion for
  doctoring. If the illness takes them, it ends there.
- **Not a duplicate of:** at the healer's side (learning from the doctor), a prayer for a friend (faith), a visit to the
  sickbed (a wish).

**S3. A piece for the hall** (`Rimfolk_R9P_Arc_HallPiece`; art, every age)
- **When:** an artist of the colony's (Artistic 6, or 3 and keen), here a month, and the colony's dining room or rec room
  with no art in it.
- **On the map:** a talk about what to make, something good made at the bench, then an install blueprint placed in the hall
  along a wall away from the doors, for the colony's own hands to set up (Quiet Wonders' dust where it is set down); then
  everyone in to see it (a gathering in the hall).
- **Ends:** "everyone came to look": a good memory, sometimes a passion for art; its lines say the piece stands in the hall
  only once it does.
- **Not a duplicate of:** art where people gather (a wish for any piece), the apprentice's masterwork (learning), the
  recurring dream (a dream made real).

**S4. The year in a book** (`Rimfolk_R9P_Arc_WeatherBook`; study, the living land)
- **When:** someone who likes to know things (Intellectual 5, or 3 and keen), here twenty days, and someone at home who has
  been here longer.
- **On the map:** days at their studies, a talk with the one longest at the colony about the years before, a whole season
  turned (the next quadrum), then the book read out at supper (a toast).
- **Ends:** "read out at supper": a good memory, and the research in hand moved on by a share of what is left (8%, 500 at
  most). Its lines read the climate's character of the season.
- **Not a duplicate of:** says what the weather will do (a quirk), the clear nights (an event of research), the old one's
  tales (a child and an elder).

## Wishes

**W1. A bout with someone better** (`Rimfolk_R9P_Wish_Bout`; fighting up close)
- **When:** someone who loves fighting up close, and the colony's best at it (6 or more, at least as good), neither
  disliking the other, never rivals; never one whose faith forbids fighting.
- **Promised:** the two are called to a bout in the open on an evening when both are free and the weather allows (the
  colony's own bout; one in twenty-five lands for real, through the budget); each finished bout teaches them. With answers
  not played out, they practise their own way. **Granted:** when it was had.
- **Not a duplicate of:** sparring partners (a story of two bouts), somewhere to train (a dummy), the drills decree.

**W2. Shown how to tend a wound** (`Rimfolk_R9P_Wish_FirstAid`; doctoring)
- **When:** someone grown who can hardly tend a wound (Medicine 3 or less), after a fight or with someone at home hurt, and
  a doctor at least three better (6 or more).
- **Promised:** a lesson at the doctor's side in the daytime (Medicine, a few hours). With answers not played out, the
  doctor shows them there and then. **Granted:** when it happened.
- **Not a duplicate of:** lessons in a skill they love (a passion), first-aid lessons (a decree for everyone), at the
  healer's side (a story).

**W3. The herd in before dark** (`Rimfolk_R9P_Wish_HerdIn`; the herd, the wild's hunters)
- **When:** one of the land's predators near the colony, the herd out, a barn or a pen to bring it into, and someone who
  handles animals.
- **Promised:** a couple of the colony's handlers walk the herd home in the evening (the play-outs' herding). **Granted:**
  when the herd is home of an evening, by whoever's hands.
- **Not a duplicate of:** a barn for the herd, a proper pen (buildings), a night with the herd (an event at a birth).

**W4. A hot meal out to the field** (`Rimfolk_R9P_Wish_HotMeal`; cooking, autumn)
- **When:** autumn, crops standing in the fields, three or more who grow for the colony, a meal in store for each, and a
  cook; only with answers played out on the map.
- **Promised:** around midday the cook takes a meal from the stores out to each of those working outside, who eats it there
  (the play-outs' rounds). **Granted:** when it happened.
- **Not a duplicate of:** the soup taken round and meals carried out to the workers (council answers), better food (a
  stock), the harvest in before the frost.

**W5. A look round the old ruins** (`Rimfolk_R9P_Wish_Ruins`; the land, study)
- **When:** old remains of no one's out on the land, away from home and under the open sky (anything whose name says it is
  from the old days, never a casket, a machine or a turret), and someone curious.
- **Promised:** they walk out by day and spend an hour there (a visit). With answers not played out, they walk out to it.
  **Granted:** when it happened; practice at study instead of a mood.
- **Not a duplicate of:** a trip out into the world (far), a look at the newcomers (animals), the strange tree.

## Life goals

**G1. A builder they trust** (`Rimfolk_R9P_Asp_TrustedBuilder`): a passion for building; Construction 10, three levels
more; sparked by raising a frame beside someone (M1). *Not a duplicate of:* stone and mortar (an ambition), mastery (any
passion to 15).

**G2. Someone people listen to** (`Rimfolk_R9P_Asp_Listened`): a passion for talk; Social 10, three levels more; sparked by
the song by the fire (M3). *Not a duplicate of:* a seat on the council, the haggler's deals (a count).

**G3. Something that outlasts me** (`Rimfolk_R9P_Asp_Outlasts`): a passion for art; Artistic 10, three levels more; sparked
by the piece set up in the hall (S3). *Not a duplicate of:* two masterworks (a count), a legacy (a deed).

Each marks its skill when reached (`GoalRewardMath.SkillFor`): it never slips and comes a little faster.

## Ambitions

**A1. Good eyes on the walls** (`Rimfolk_R9P_Amb_GoodEyes`): three grown people at Shooting 8 or more; never pitched by one
whose faith forbids fighting. **Reached:** a cup to the colony's good shots. *Not a duplicate of:* ready hands (up close),
the hunters' year (tribal hunting), hold the line (defences built).

**A2. Voices for the colony** (`Rimfolk_R9P_Amb_Voices`): two grown people at Social 10 or more. **Reached:** a toast to the
colony's voices. *Not a duplicate of:* the peacemaker's seat, good neighbours (goodwill).

**A3. Busy benches** (`Rimfolk_R9P_Amb_BusyBenches`): sixty things made at the colony's benches while it runs (the game's
record), only with someone crafting. **Reached:** an evening for the makers. *Not a duplicate of:* a cook's five hundred
meals (one person's), into the rock (cells dug).

## Moments between people

Each a share of the day's draw, between two who are near each other, read from the map; plain words; every age's lines.

**M1. Raising the frame** (`Rimfolk_R9P_Soc_Frame`): two at the same building work; one holds while the other fixes, and
shows them how to check it's true. The other learns a little building; a good memory each. *Not a duplicate of:* built
something together (a memory of a finished building), good company at the work.

**M2. A word at the bedside** (`Rimfolk_R9P_Soc_Bedside`): one at the game's own doctoring and one in bed; the doctor talks
them through it. The doctor learns a little; the patient a little comfort. *Not a duplicate of:* patched up while down (a
memory of a rescue), a visit to the sickbed (a wish).

**M3. A song by the fire** (`Rimfolk_R9P_Soc_Song`): one at their ease outside of an evening and one beside them; they sing
together. A little recreation each and the shared memory of the singing (R1). *Not a duplicate of:* a summer evening (sat
out together), the winter evenings (talk), music in the colony (a wish).

**M4. The first warm morning** (`Rimfolk_R9P_Soc_WarmMorning`): two out in the open on a clear spring morning; they stop
work and stand in the sun. A little comfort each and the shared memory of the morning (R2). *Not a duplicate of:* the
spring sowing (work), an early spring (an event).

## Shared memories

Each talked over by the talk that exists (an opening, a reply and a close, in every voice), and fading in its time.

**R1. The song by the fire** (`Rimfolk_R9P_Mem_Song`): "joined in the singing in the autumn of 5503 together". *Not a
duplicate of:* a summer evening, a gathering together.

**R2. The first warm morning** (`Rimfolk_R9P_Mem_WarmMorning`): "stood out in the sun together on the first warm morning of
5504". *Not a duplicate of:* the spring sowing, a day kept together.

**R3. The coat** (`Rimfolk_R9P_Mem_Coat`): "A made B the coat in the autumn of 5503", given by S1's end. *Not a duplicate
of:* taught and learned, a debt remembered.

## Quirks

Each picked up after a memory of the round, at a small chance, toward the two a colonist holds at most, fading in its time,
with journal lines in six voices, a dream of its own and a word over the head when it fits (`R9PLives.Bubbles`, hooked into
`Immersion/HabitBubbles.cs`; the pools in `Defs/FlavorPoolDefs/Rimfolk_Round9_Together_Bubbles.xml`).

**Q1. Pats every wall they build** (`Rimfolk_R9P_Quirk_PatsTheWall`): from raising a frame. **Shows:** while building or
mending. *Not a duplicate of:* measures twice, knocks on wood.

**Q2. Talks the patient through it** (`Rimfolk_R9P_Quirk_TalksThemThrough`): from the bedside, the lesson in tending a
wound, or nursing someone through. **Shows:** while tending. *Not a duplicate of:* steady hands, swears by a healer's salve.

**Q3. Notices everyone's worn clothes** (`Rimfolk_R9P_Quirk_EyeForClothes`): from making the coat. **Shows:** with someone
a few steps away in the same room wearing something worn below half. *Not a duplicate of:* mends their own clothes,
can't stand a mess.

## Dreams that change something

Fields as in `Council_Dreams.xml`; first person, plain, every voice.

**D1. The bandage** (`Rimfolk_R9P_Dream_Bandage`; a passion for doctoring): Medicine practice (400). *Not a duplicate of:*
stitches (the surgery inspiration), the fever dreams.

**D2. The right words** (`Rimfolk_R9P_Dream_RightWords`; a passion for talk): Social practice (400). *Not a duplicate of:*
a good bargain (the trade inspiration), talked round (recruitment).

**D3. The likeness** (`Rimfolk_R9P_Dream_Likeness`; a passion for art): Artistic practice (400). *Not a duplicate of:* the
spark and the shape (the creativity inspiration).

**D4. Something at the pens** (`Rimfolk_R9P_Dream_AtThePens`; a nightmare; autumn and winter; a passion for animals): the
wish for the herd in before dark (W3). *Not a duplicate of:* the omen of the manhunters, followed home (taming).

**D5. The bleeding** (`Rimfolk_R9P_Dream_Bleeding`; a nightmare within two days of an attack): the wish to be shown how to
tend a wound (W2). *Not a duplicate of:* the gap in the wall (defences), the battle again (shaken).

The quirks' dreams: the walls (Q1, Construction practice 150), the patient (Q2, Medicine practice 150), the seams (Q3,
Crafting practice 150).

## Callers at the gate

Each told from data, from a people of about the colony's age, an ordinary share of the visitors' draw (0.65) and not seen
again for 45 days; silence sends them on; nobody is hurt.

**C1. A herb-doctor** (`Rimfolk_Evt_R9P_HerbDoctor`; the wet forests: a tile of 18 °C and 1,400 mm or more): ten bundles of
herbal medicine set down at the gate for silver (80 to 150, worth 100); a day with the colony's doctor (a lesson at the
visitor's side, Medicine 1200); send them on. *Not a duplicate of:* the hedge healer (any land, a cure), the herb-gatherer
(leave to gather).

**C2. A camel driver** (`Rimfolk_Evt_R9P_CamelDriver`; the dry land: 700 mm or less, 10 °C or more): a young camel handed over
(Vanilla Animals Expanded's, else the game's dromedary); a day with the camels for the colony's handler (Animals 1200); water
and a meal carried out (2 goodwill); send them on. *Not a duplicate of:* the drovers (a pair of beasts), the musher (a cold
land's dogs).

**C3. A weaver on the autumn road** (`Rimfolk_Evt_R9P_Weaver`; autumn, land with a cold season): a hundred lengths of cloth
set down at the gate for silver (110 to 200, worth 150); a day at the bench with the colony's tailor (Crafting 1200); send
them on. *Not a duplicate of:* the joiner (a chair), the carter (wood and hay).

## Encounters

A visitor and one of the colony's grown people; plain words.

**X1. Eyes against the glare** (`Rimfolk_R9P_Enc_Glare`; the tundra and the boreal forest, winter, by day outside): how
their people keep the glare of the snow out of the eyes (Crafting 200, a mood). *Not a duplicate of:* the frost's breath,
the cold's trick.

**X2. A splint that holds** (`Rimfolk_R9P_Enc_Splint`; a hurt colonist): how their people bind an injury for the road
(Medicine 200, a mood). *Not a duplicate of:* war stories, the hedge healer.

**X3. Reeds for a roof** (`Rimfolk_R9P_Enc_Reeds`; a lake, a river or a marsh, summer and autumn, by day): which reeds their
people cut for a roof; the colonist goes down to the water to look (a visit), Construction 200, a mood. *Not a duplicate
of:* the reeds (the marsh's own), the river ford.

## Missions

**M1. Hands for the orchard** (`Rimfolk_R9P_Mission_Pruning`, `MissionHands`, kind `pruning`; winter): two of the colony's
growers (Plants 5 or more) by caravan to a friendly town for a day and a half in its orchard; pay, a gift, what they learned
and the town's memory of who came; half the stay earns half. *Not a duplicate of:* hands for the ice harvest (builders), a
neighbour's harvest (a world event's).

**M2. Cloth for their winter clothes** (`Rimfolk_R9P_Mission_WinterCloth`, `MissionDelivery`, kind `wintercloth`; autumn):
cloth, leather or wool for a tribe, a village, an industrial or a spacer people (80 to 220, the textiles and everything under
them), collected at the gate by their carts, paid at half again its worth. *Not a duplicate of:* fuel for their winter,
the road's stores.

## Files

- `Defs/ArcDefs/Rimfolk_Round9_Lives_Arcs.xml` (the stories and their talks), `Defs/WishDefs/Rimfolk_Round9_Lives_Wishes.xml`,
  `Defs/AspirationDefs/Rimfolk_Round9_Lives_Aspirations.xml`, `Defs/AmbitionDefs/Rimfolk_Round9_Lives_Ambitions.xml`,
  `Defs/ThoughtDefs/Rimfolk_Round9_Lives_Thoughts.xml`, `Defs/DreamDefs/Rimfolk_Round9_Lives_Dreams.xml`,
  `Defs/SocialEventDefs/Rimfolk_Round9_Together_SocialEvents.xml`, `Defs/SharedMemoryDefs/Rimfolk_Round9_Together_Memories.xml`,
  `Defs/FlavorPoolDefs/Rimfolk_Round9_Together_Talk_Memories.xml`, `Defs/QuirkDefs/Rimfolk_Round9_Together_Quirks.xml`,
  `Defs/FlavorPoolDefs/Rimfolk_Round9_Together_Bubbles.xml`, `Defs/IncidentDefs/Rimfolk_Round9_Visitors_Callers.xml`,
  `Defs/EncounterDefs/Rimfolk_Round9_Away_Encounters.xml`, `Defs/MissionDefs/Rimfolk_Round9_Away_Missions.xml`.
- `Languages/English/Keyed/Rimfolk_Round9_People.xml` (`CC_R9P_*`, and the life goals' sparks in words).
- `Source/ColonyCouncil/Arcs/Round9People.cs` (classes `R9P*`: four story workers, five wish workers, the quirks' words over
  the head, the Quiet Wonders moments), `Source/ColonyCouncil/Arcs/Round9PeopleMath.cs` (`R9PMath`, linked in
  `Tools/Tests/Tests.csproj`), the test `Tools/Tests/Round9PeopleTests.cs`, this page.
- Shared files touched, one entry each: `Source/ColonyCouncil/Immersion/HabitBubbles.cs` (`R9PLives.Bubbles(Add);`),
  `Tools/Tests/ImmersionTests.cs` (the three new spoken pools), `Tools/Tests/ArcTests.cs` (the stories' tags: spring, fall,
  made, placed, installed and the six characters of the season), `Tools/Tests/NeighboursFourTests.cs` (the two missions
  among those that share the missions' one draw), `Tools/Tests/Program.cs` (the test appended), `Tools/Tests/Tests.csproj`
  (the math linked). No `Sched` offset, no saved collection (nothing for `Tools/save_estimate.py`), no Almanac keyword
  changed, no new effect class (so nothing for `Tools/playout_audit.py`).

## Not tried in the game

None of it has run in the game; every static check and test passed. Worth watching in play:
- The coat: which recipes the player's benches offer as a warm outer garment (the game's parka and duster, the active mods'
  coats) and that armour is never picked; that the other takes the Wear job and keeps the coat on under their outfit policy
  (a policy that forbids it may take it off again, after the story has ended).
- The piece for the hall: the install blueprint's spot along a wall (it avoids doors and anything standing there; it may
  still sit in a corner the player would not choose), and that `QualityUtility.SendCraftNotification` gives the story the
  sculpture inside its crate.
- The evening bout called from a wish (`DrillBouts.Begin` with the form "spar"), as the sparring story's is.
- The herd walked home (`WorkTask.Herd`) when a predator is near, and the wish met when the herd is home of an evening.
- The hot meal: the rounds' meals carried out to those working outside at midday in the autumn fields.
- The ruins: which buildings of the player's map count (the game's ancient remains, Real Ruins' pieces), and that the walk
  out reaches them.
- The callers' land rules: the herb-doctor on tropical tiles (18 °C, 1,400 mm), the camel driver on dry ones (700 mm or
  less, 10 °C or more), and Vanilla Animals Expanded's camel spawning young.

## Mods that would help (from `docs/player-mods`, subscribed and not enabled)

Nothing here needs a mod the player hasn't enabled. Of the subscribed mods that are off:
- **Medieval Tailor Continued** (https://steamcommunity.com/sharedfiles/filedetails/?id=3512201406; catalogued for 1.5 to
  1.7): a winter coat and a short coat worn over the body, which the coat for the winter would pick in a medieval colony
  without a change, and more for the weaver's cloth to be sewn into.
- Not suggested: **Medieval Total Rim: Animals** (3806262056) has horses, sheep and hounds but no camel, so it adds nothing
  the camel driver could hand over; **Medieval Medicines Medieval Overhaul Edition** (2883228057) would give the herb-doctor
  more to sell, but it needs Medieval Overhaul, which is catalogued only up to 1.6.
