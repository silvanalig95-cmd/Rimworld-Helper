# Camps and other people deciding for themselves

The player, 2 December 2026: "every pawn should ultimately decide individually what to do when it's the right time to do
it ... it shouldn't always be a group decision by default. And pawns should also be, so to say, doing something for as
long as they're staying." Before this, a camper's next job came from one fixed list read against one clock for the whole
camp (`CampDayMath.HourOf`: night 22 to 6, work 7 to 17, supper 17 to 19, the evening fire), so everyone ate, worked, sat
by the fire and slept on the same hours, and once the day's chores ran out the duty's wander near the fire took over.

Code: `Source/ColonyCouncil/Camps/NpcRhythmMath.cs` (the pure rules, tested in `Tools/Tests/NpcRhythmTests.cs`),
`Camps/CampRhythm.cs` (the game side), `Camps/CampWork.cs` (`JobFor`, `JobOf`), the new jobs in
`Defs/CampDefs/Rimfolk_CampRhythm.xml`, the new lines in `Defs/FlavorPoolDefs/Rimfolk_CampDay_Lines.xml`.

## How a camper chooses now

Each time one of them finishes a job (the game's think tree, never per tick), `CampWork.JobFor` asks, in this order:

1. **Their needs, by their own rhythm.** Every person has a day of their own (`NpcRhythmMath.Of`), worked out from who
   they are and their traits, the same every time and never saved: they get up between about five and seven and a half,
   turn in between nine and half past eleven, take their meals up to three quarters of an hour earlier or later than
   the others, sit down to a meal at their own level of hunger and take their own time over it. Traits move it: a night
   owl is up past midnight and asleep through the morning, the industrious get up earlier and the lazy later, a quick
   sleeper is up later and earlier, a gourmand eats sooner and lingers, an ascetic later. So a meal comes when they are
   hungry at their own mealtime (or starving at any hour), and sleep at their own night or when worn out.
2. **The last walk before they go**, a land kind's night work (the monolith's watchers, a bed out of the storm), then
   **their turn at the night's watch** (below), then **their sleep**.
3. **What they were sent to do** (grown-ups): their part in packing up (joined at their own pace, below), an errand into
   the colony, something to bring over for the colony, a colonist lying hurt nearby.
4. **Their own choice** (`Camp.Chosen`). What they are already about goes on while its while lasts (an hour or two for
   work, half an hour to an hour for a talk or a walk: `NpcRhythmMath.HoldHours`), unless it no longer fits their hour
   or something else now draws them far more (supper due for the best cook, the camp still to be put up, a story begun
   for a child: `NpcRhythmMath.Keeps`). Otherwise they draw a new doing by weight among what is open to them now
   (`NpcRhythmMath.Weight`):
   - the part of their own day (work by day, the fire and company of an evening, quiet things if they are up in the night),
   - their needs (the tired rest, more so just off the road; the heat sends them to lie down in their tent at midday,
     the cold to the fire),
   - their skills and passions (`NpcRhythmMath.Apt`: the best cook cooks supper, a good hand takes to the day's work,
     a good talker tells the stories),
   - their traits (the industrious work more and the lazy rest more, the kind seek company, a loner walks the camp's ground,
     the devout pray, a scoffer never, a war party keeps its weapons in practice),
   - a taste of their own for each thing (`NpcRhythmMath.Taste`, from 0.7 to 1.4: some like the fire more, some a walk),
   - and what the others are already at, read from the camp's look at itself each 250 ticks: chores and the day's work
     spread out (fewer take what others are already doing), one cook and one storyteller at a time, while the fire, a
     talk and a story draw people.
   What they just gave up for want of anything left in it weighs half for the next draw. When nothing they would choose
   can be done right now, they sit by their fire; the wander near it is the last resort, reached only in the minutes
   they take in their spot on arriving, or when the fire itself can't be reached.

The camp's look at itself (`Camp.LookRound`, in its existing 250-tick pass) holds what all of them read: who is at what,
building still to do, chores waiting (kills to fetch, the fire low), supper not yet cooked, kills to dress, the day's
work still open, the market open to them, the fire, their animals, children about, the weather, their best cook and the
order of the watch. Nothing new is saved: what each is about is kept for the session, and after a load each chooses
afresh as their job ends.

## What they can do (the pool)

| Doing | Job | Who and when |
| --- | --- | --- |
| Rest | the game's lying down, in their own bed (their tent's shade) or by the fire, an hour or so | the tired, just off the road, the heat of midday, the lazy more |
| Build | the camp's building, as before (`Build`) | most of them while the camp goes up; once it stands, in their working hours |
| Chores | fetch kills and wood, build up the fire (`Rimfolk_CampTendFire`, new), repack, stow, a porter's load, mend their camp, clean their ground | by day, spread out; not looked for again for an hour once there are none |
| Labour | the smith's mending gift, the trader's stall, the kind's own work (`LandJob`, its task), the hunt, the felling, rock, wild plants, a catch, something made | in their working hours while the day's work is open |
| Cook | supper at the fire (`Council_CampCook`), kills dressed (`Council_CampButcher`) | the best cook at their supper hour; another only late with nobody at it |
| Animals | the drovers at the herd (their task), anyone else brushing down a beast of theirs (the visitors' `Rimfolk_IdleAnimal`) | by day; one sees to them after the road |
| Market | over to the colony's market stalls (`CampMarket`) | one at a time, by day |
| Fire | sitting by their fire (`Council_CampSit`, its length their own) | of an evening most, in the cold, up in the night |
| Talk | over to one of their own at leisure and a while at their side (`Rimfolk_CampTalk`, new), a word through `Speech.Say` | grown-ups, the kind more, a loner less |
| Game | cards, dice or stones with one of their own at leisure (the visitors' `Rimfolk_IdleCards`) | of an evening |
| Stories | telling the children a story by the fire (`Rimfolk_CampStories`, new) | one grown-up at a time, with children about |
| Listen | a child sat by the teller (`Rimfolk_CampListen`, new), the teller's word to them | children, while a story is told |
| Pray | at their shrine, else by the fire (`Council_CampPray`) | the devout, mornings and evenings |
| Practise | a gun cleaned, a bow oiled, a blade sharpened (`Rimfolk_IdleSharpen`), sparring with their shadow (`Rimfolk_IdleTrain`) | grown-ups, a war party much more |
| Mend | their worn clothes (`Rimfolk_IdleMend`), else a piece of their camp, else whittling | the worn, of an evening |
| Pastime | a pipe (not for one who keeps off drugs), a song, whittling (the visitors' jobs) | of an evening |
| Walk | a stretch round the camp's ground: to a spot at its edge and a look out (`Rimfolk_CampWalkRound`, new) | grown-ups, a loner more |
| Watch | a turn at the night's watch at the camp's edge (`Rimfolk_CampKeepWatch`, new) | by turns, below |
| Play | a child running from spot to spot near the fire (the visitors' `Rimfolk_IdlePlay`) | children |

The visitors' jobs a camper borrows (`Rimfolk_Idle*`) are held by the camp's own rules (`Camp.StintHolds`, asked by
`IdleHours.Still`): the camp stands and is at peace, no real attack on the map, not their time to pack, not starving or
worn out. Children never build, work, cook, keep watch or go to the market. A baby chooses nothing.

**The night's watch.** In a camp of three grown-ups or more that lives here (not neighbours settled for good, not a kind
that keeps its own watch, not sheltering in the colony), one of them (two from six) keeps watch for each three hours from
nine at night to six in the morning, the turns going round from night to night (`NpcRhythmMath.OnWatch`). Asleep when
their turn comes, they are woken for it once rested enough (the camp's 250-tick look); someone too tired sleeps through
their turn.

## Group moments, and how each joins

These stay group moments, but nobody moves on the same tick as the rest (`NpcRhythmMath.JoinDelay`: a delay of their
own within a spread, the one the moment turns on at once):

- **Arriving.** Each takes in the spot for a moment (up to about twenty game minutes, the leader at once), then
  chooses: most build (the camp still to be put up outweighs anything else), but the tired rest after the road, the
  hungry eat, one sees to the animals, and the children play nearby.
- **Packing up.** Each joins the packing over a quarter of their packing hours (an hour at most), going on with what
  they were about until then; with children about and three grown-ups or more, the most sociable keeps the children and
  joins last (`Camp.JoinsPacking`). Leaving itself follows the packing as before.
- **Called to a fight, standing guard, at ease again.** The camp's group changes plan through
  `TransitionAction_InTurn` in place of the game's ending everyone's work at once: a war party takes up arms within
  seconds of the call (a spread of 400 ticks), a camp stands guard against a band within minutes (750, each woken), and
  goes back to its own doings over half an hour or so (1500). Who is still to hear of it is told on the camp's 250-tick
  pass; work they took up since is left as it is.
- **The rites.** The stone-raisers' rite and the novices kneeling at the colony's god's place (`CampRound2.cs`), the
  rain-callers' dance (`CampRound3.cs`) and the pilgrims' dawn and dusk prayers (`Gods/World/GodCamps.cs`) are joined in
  turn (`Camp.JoinInTurn`): the first at once, the others over about twenty-five game minutes, each finishing what they
  were at first.
- **Flight and war stay at once for all**: hurt by the colony, at war with it, or scattering from a raid, they drop
  everything together, as anyone would.

## Other people staying on the map

- **Rimfolk's visitors at their spot** (`Visitors/VisitorWork.cs`): they lie down at their own night
  (`VisitorWork.WantsSleep`), and take a stint of the work they came for or an evening by their fire by the hour as they
  live it, and not every time it comes up (`VisitorWork.Takes`: the industrious nearly always, the lazy one time in two,
  the kind sooner to the fire); the rest of their time is their own idle hours as before. Their work and their music end
  by the same own hour.
- **Guests hosted by the colony** (`Missions/Hosting.cs` `WantsSleep`: feast guests, envoys, callers, a storyline's
  guests, those who came to trade learning, a mission's remembered guests) go to bed at their own night, not all at ten.
- **Feast guests** about the colony between the feast's own moments are a group of the visitors' idle hours
  (`IdleGroup.Feast`, within 18 cells of where the day's feast takes them): a talk, a seat, the fire, a game, their
  animals, a walk, rather than wandering where they stand.
- **Parties waiting at the colony's gate** for its answer (a ransom's messengers, a match's escort, a parley, a ward's
  kin, an oath's retinue: `IdleGroup.Waiting`) do only what can be done where they stand, within five cells of the gate:
  a talk or a game among themselves, a bite or a smoke of their own, a seat or a fire close by, shelter from the rain,
  their clothes or weapon seen to, a song, their animals, the children at play, sleep on the ground on a long night;
  they stand and wait part of the time.
- **War parties**: in a fight they fight; held at the edge, there is danger on the map and nothing idle is given; once
  the fight is over and they make camp, they are a camp like any other (with weapons practice weighing more).
- Unchanged: the envoys and the game's own visitors and caravans already had their idle hours; Hospitality runs its own
  guests; couriers, the post rider, raiders and drovers passing need nothing; the colony's own gatherings (play-outs) are
  the colony's people.

## Each one a person (NPC mind 2)

The player's go of 5 December 2026 ("B. Each one a person", for every group). The rules are in `Camps/NpcMindMath.cs`,
the game side in `Camps/NpcMind.cs`; the tests in `Tools/Tests/NpcMindTests.cs`.

- **Who they are in every choice**: their traits, skills, passions and mood weigh on the visitors' idle hours
  (`NpcMindMath.IdleFactor`, read into `IdleHoursMath.Weights`) and on a camp's own day (`NpcMindMath.CampFactor`, into
  `NpcRhythmMath.Weight`). The industrious are longer at the busy things (mending, carving, practice, fishing) and the
  lazy longer sitting about (`StintScale`); the kind keep company and see to the animals, the abrasive and loners walk
  and read; the greedy play cards and, with silver of their own, count it over in a quiet spot (`IdleDoing.Count`); a
  good shot practises, an artist plays, a thinker reads (their skill and passion, `SkillFactor`). Rimfolk's visitors take
  up the work they came for less often when unhappy and are at it longer when industrious (`WorkMood`, `WorkPace`).
- **New groups in the idle hours**: Rimfolk's visitors in the room they were shown at night (`IdleGroup.Indoors`, only
  the quiet things there), hired hands and guards off duty near their post (`Hired`, short stints), a war band standing
  by where it waits (`WarBand`, its weapons and its fire, never with an enemy within 30 cells). Envoys' and feast guests'
  indoor duties are only danger shelters, so they are left alone.
- **One or two wants a stay** (`NpcMindMath.PickWants`), from who they are and what the colony has within a long walk:
  the colony's shrine of their faith (the devout), its best crafter (the crafty; a colonist of Crafting 10 or more), a
  colonist they know from before, the colony's children (a child), its art, games, instruments, books, telescope or
  animals, its market stall. What they missed last time is three times as likely. They go after them on the map: the
  doing weighs four times as much while open (a camp's people now and then from their own choices,
  `NpcMind.CampWantJob`), and a stint of a quarter of an hour or more meets it; with a colonist it adds warmth between the two
  in the outsiders' book and at their camp. The why shows in the Doing line ("they wanted to see the colony's art").
- **Met or not**: they leave content (a good stay, half their wants met), let down (a poor stay, or most unmet) or
  neither (`Parting`); a group leaving mostly one way is told once. Each remembers it (`NpcKnown`: how they left, the
  want they missed, the colonist they liked), their notable's regard moves by two, and next time they come gladder or
  warier and greet that colonist by name.
- **Mood that shows**: their stay's mood is the game's own, lifted by each want met, lowered by each still open late in
  the stay, by a poor last stay and by a quarrel (`StayMood`). The unhappy sit about more and keep to themselves; the low
  and the uneasy now and then quarrel with one of their own beside them (one in twenty an hour for the low, twice that
  for the abrasive, a third for the kind): a sharp word and the game's own insult, which comes to blows only at the
  game's own chance for an insult, and a fight is told. An unhappy group leaves sooner (a quarter of what is left, at most
  a day for a camp and six hours for a visit); a content one with half its wants met stays a little longer (never past
  the colony's limit on a camp's stay, never sooner while a story holds one of them). Only camps, the game's visitors and
  trade caravans shift; Rimfolk's visits, envoys and feasts end when their own story does. A content guest gives the
  colonist they liked keeping company a small thing of their own, once a stay (5 to 15 silver of their purse, else a
  bite of their food; never a trader's goods or a camp's).
- **Friends and grudges** (`Fondness`: the game's opinion, the outsiders' book at half, the colonist's time at their camp,
  their camp's friend): they go to those they like as if they were nearer, never to those they keep away from, and avoid
  spots near them; the kind go first to a colonist who looks unhappy.
- **Never nothing**: where nothing they'd choose can be had, the quiet things are tried in turn (`NpcMindMath.Fallbacks`:
  a seat, the fire, a word with one of their own, a pipe, whittling, mending, their weapon, a song) before a stroll; a
  camp's people up at night sit by their fire instead of wandering about the camp.

## A camp's day from the simulation

`Tools/Tests/NpcRhythmTests.cs` simulates five camps of six grown-ups and two children over three days in five-minute
steps, each with its own luck, deciding as the game side does (run with `RIMFOLK_RHYTHM_SAMPLE=1` to print the first
camp's second day). Aldo is the best cook, Bea an industrious hunter, Cato lazy, Dara a night owl, Edda kind, Finn a
recluse, Gil and Hana children. A sample:

| Hour | What each is at |
| --- | --- |
| 8:00 | Aldo mending, Bea and Edda at chores, Cato and Dara still asleep, Finn resting, Gil and Hana playing |
| 11:00 | Aldo and Finn at chores, Bea and Edda at the day's work, Cato by the fire, Dara with the animals, Gil and Hana playing |
| 14:00 | Aldo resting, Bea, Cato and Finn with the animals, Dara at chores, Edda asleep after her watch, Gil playing, Hana by the fire |
| 17:00 | Aldo cooking supper, Bea at a game of cards, Cato with the animals, Dara at chores, Finn mending, Gil and Hana playing |
| 20:00 | Aldo at cards, Bea mending, Cato, Edda and Finn by the fire, Dara talking, Gil playing, Hana with the animals |
| 22:00 | Aldo at cards, Bea and Finn asleep, Cato and Dara on watch, Edda and Gil by the fire, Hana asleep |
| 1:00 | Edda and Finn on watch, the rest asleep |

In each camp the tests check that they lie down for the night over several hours and get up over several, that never
all of them change what they do in the same quarter hour, that they are at two or three different things at once by day
and of an evening, that they do a dozen kinds of thing, that they are left to wander in under one choice in fifty and
fall back on the fire in under one in ten, that the children never work, the turns at the watch go round, the night
owl is up at one in the morning and everyone eats and sleeps; over all five, that the best cook cooks most suppers, the
industrious hunter works more than the lazy one, and someone keeps watch at ten, one and four on most nights.

## Performance

The choice runs only when a camper's job ends. What all of them read is worked out once per camp on its existing
250-tick pass; a choice looks at that, at the person themselves and at the handful of their own people (a companion at
leisure). Nothing scans the map per choice beyond what the old job giver already did inside the doings it now reaches
less often (fetching, building). No new `Sched` slot, no new Harmony patch, nothing new saved.

NPC mind 2 adds one pass an hour on the outsiders' talk tick (`Pass.NpcMind`, no slot of its own): per home map, the
people of camps and visiting groups, each read from their stay's few values and the game's mood. Fondness is kept an
hour per pair. Saved: the stays now on the map (at most 120) and what each remembers of their last (at most 150, let go
after 240 days), values only.

## What to watch in the game

- A camp's first hours: most should build, one or two lie down or see to the animals, the children play; they should not
  all start on the same tick.
- Supper: the best cook should cook it most days at their own supper hour (the camp's meals depend on it). If a camp goes
  hungry, look at whether its cook keeps choosing other things (the dev log of the camp's jobs).
- The night's watch at the camp's edge in turns, and whether the watcher looks right out there (facing out from the fire).
- The borrowed visitors' jobs (cards, mending, sparring, a pipe, a child at play) on campers: that they hold their full
  while and end when the camp packs or a real attack comes.
- Packing: people should drift in to pack over the first hour, one minding the children until last.
- A camp standing guard against a band: everyone should be woken and at the fire within a few minutes.
- Feast guests and parties at the gate doing small things of their own, the gate parties never wandering off from the gate.
- Rimfolk's visitors going to bed and setting to their work at different hours.
- NPC mind 2: a visitor going to the colony's shrine, art or best crafter with the why in the Doing line; an old face
  greeted by name on a second visit; an unhappy group grumbling, now and then quarrelling and leaving sooner (the
  message); a content guest leaving a small gift by a colonist; the dev tools' log of the idle hours lists each person's
  mood, wants and what became of them.
