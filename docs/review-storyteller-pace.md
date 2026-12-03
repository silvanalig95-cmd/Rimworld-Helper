# Review of the storyteller layer and its pace (2 December 2026)

The player, 2 December 2026: "do another large content expansion & review & improvement", and the standing request for
reviews: "testing whether everything works properly as intended, whether it actually has also impacts on the game ...
whether ... existing content ... can be just further enhanced". This part: Rimfolk's storyteller layer as a whole, never
reviewed before, and how Rimfolk's own events, questions and letters are spaced against the storyteller's.

Read: `Story/StoryPace*` (the event and threat densities, 0.343.0), `StoryLevers`, `StoryComps` (the ways' own parts),
`StoryReasons`, `StoryDirection`, `StoryWays*`, `EventRecord*`, `QuestPlaces*`, `QuestGuard*`, `Pace.cs`, `PaceVisit.cs`
(how fast Rimfolk's people walk: no storyteller pace there), `CouncilDynamics.cs`, `Standing.cs`, `Causes.cs`, `SlowTime.cs`,
`Lean/MapFacts*` (the danger reading), `Lean/LetterGap.cs`, `UI/Tell*` (the teller), the happenings' frame
(`Happenings/Happenings.cs`, `IncidentWorker_Happening.cs`), the council's questions' schedule (`Dilemmas/Dilemmas.cs`) and
the camps' timer. The gods' own pace was reworked just before (`docs/review-gods-pace.md`) and is left; only its total is
counted here. The player's newest save (Eastern Menistan, 1.7, Randy on Hard, day 25) was read as text for its events
record, its letters and its storyteller.

The fixes are kept by `Tools/Tests/ReviewStorytellerPaceTests.cs` (with the measured caps); `DangerAndPaceTests` follows the
new danger rule.

## How it was measured

    python3 Tools/Balance/story_pace.py                         # the tables below: the storyteller's, every letter, busy days
    python3 -I Tools/Balance/story_pace.py --save PATH.rws      # and what a save's last days brought, read as text
    dotnet run -c Release --project Tools/Balance -- --storytellers . --pace          # every storyteller at the default pace
    dotnet run -c Release --project Tools/Balance -- --storytellers . --pace-before   # the ways' named happenings as before
    dotnet run -c Release --project Tools/Balance -- --tell . --colonists 6           # Rimfolk's own telling, by the teller

`story_pace.py` works the storyteller's part out from its own parts (Cassandra's as `StorytellerSim.cs` keeps them from the
game's def, Randy's as the game's def has them and four of the player's storyteller mods copy them), each scaled as
`StoryPaceMath` scales it, its defaults read from the source. Rimfolk's own part is the balance simulator's day
(`docs/balance-report.md`, six colonists, average play); what the simulator doesn't model comes from the constants (camps,
world events) or from the player's save (the evening's news letter, the gods' cards, the game's own letters that are not the
storyteller's: someone joins, an inspiration, a title, a psylink, a death). A season is fifteen days, a year sixty.
`--storytellers` gained `--pace` and `--pace-before` in this review, so the ways' threats can be held against the classic
pace at the pace the game actually runs.

## The table: what reaches the player, by kind

Worked out again on 3 December 2026 at the new default, everyday events x1.35 (the player: "we can increase the overall
event density a little bit"), with the balance simulator now drawing Rimfolk's events at that pace too; at x1.25, when this
review was written, the storyteller's own came to 1.07 a day with Cassandra, every letter to 3.3 a day, the council's
questions to 0.50 and the days with five letters or more to 22%. What it says below was written at x1.25 and still holds.

The storyteller's own, at the default pace (everyday events x1.35, threats x1):

| Cassandra (the classic) | As the game has it, a day | At the default pace, a day | A season | A year |
|---|---|---|---|---|
| big threats | 0.14 | 0.14 | 2.1 | 8.5 |
| small threats | 0.05 | 0.05 | 0.7 | 2.7 |
| everyday events (the misc pool, Rimfolk's events among them) | 0.21 | 0.28 | 4.2 | 16.9 |
| traders | 0.08 | 0.11 | 1.7 | 6.8 |
| visitors | 0.07 | 0.09 | 1.4 | 5.4 |
| travellers (messages) | 0.10 | 0.14 | 2.0 | 8.1 |
| orbital traders (messages) | 0.07 | 0.09 | 1.4 | 5.4 |
| quests offered | 0.17 | 0.23 | 3.4 | 13.5 |
| sickness | 0.02 | 0.02 | 0.2 | 1.0 |
| **all** | 0.90 | 1.14 | 17 | 68 |

Randy (one pool, about every 1.35 days a draw) at the default pace: 1.10 a day (0.86 as the game has it), its threats 0.16 a
day as the game has them, its everyday pool 0.38, its traders, visitors and travellers 0.26, quests 0.14.

Every letter, the base game and Rimfolk at the defaults (Cassandra, six colonists, average play):

| Kind | A day | A season | From |
|---|---|---|---|
| The storyteller's threats | 0.19 | 2.8 | its parts |
| The storyteller's everyday events, traders and visitors | 0.36 | 5.4 | its parts, less Rimfolk's share of the misc pool |
| Quests offered | 0.23 | 3.4 | its quest slot |
| Rimfolk's events, drawn in the storyteller's everyday pool (at most) | 0.14 | 2.1 | at most half of it |
| The council's questions (every kind: dilemmas, the calendar, meetings, events and world events with answers, camps) | 0.52 | 7.8 | balance simulator |
| Wishes voiced (letters) | 0.50 | 7.5 | balance simulator |
| Rimfolk's letters that only tell | 0.40 | 6.0 | balance simulator |
| The evening's colony news (a letter on a day with something that matters) | 0.17 | 2.6 | the player's save |
| Camps' letters and questions | 0.04 | 0.7 | 1.5 camps a year |
| World events' letters and questions | 0.06 | 0.8 | 1.3 a year |
| The gods' cards | 0.05 | 0.8 | the player's save, the gods' pace |
| The game's own other letters | 0.74 | 11 | the player's save |
| **All letters** | **3.4** | **51** | |
| of them Rimfolk's | 1.9 | 28 | 55% |
| Messages: Rimfolk's, and the game's travellers and orbital traders | 0.60 and 0.23 | | |
| Lines in the evening's news | 1.7 | 26 | balance simulator |

The player's save, days 9 to 26 (17.5 days, Randy on Hard, about two hundred mods), 78 letters, 4.5 a day:

| Kind | Letters | A day |
|---|---|---|
| Other letters (the game's, the mods' and Rimfolk's that only tell) | 27 | 1.55 |
| Quests (the game's and the mods': Vanilla Quests Expanded, the labs) | 11 | 0.63 |
| The storyteller's threats | 10 | 0.57 |
| Rimfolk's questions | 9 | 0.52 |
| Rimfolk's decrees as the player declared them | 6 | 0.34 |
| Rimfolk's wishes | 6 | 0.34 |
| Rimfolk's update letter (four updates in those days) | 4 | 0.23 |
| Rimfolk's evening news and world news | 4 | 0.23 |
| The gods' cards | 1 | 0.06 |

Its events record (30 days): 6 threats, 17 everyday events, 1 of Rimfolk's events, 9 council questions, 1 god's card, nothing
held back. Without the update letters and the decrees the player declared, about 3.9 letters a day, Rimfolk's about 1.6.

Busy and quiet days (200 colony-years, Cassandra's threat cycle of 4.6 days on and 6 off, a fight on the map for half a day
after a big threat and a quarter after a small one, the rest as streams at their rates):

| | Before | After |
|---|---|---|
| Days with no letter | 3% | 3% |
| Days with five letters or more | 24% | 24% |
| Longest run of days with one letter or none (median year) | 2 | 2 |
| Rimfolk's questions a day | 0.52 | 0.52 |
| of them asked while a fight is on | 7.8% | 0 |

## What it says

- **The total is a few a day, not more.** About three letters a day at the defaults with the base game, about four in the
  player's game with its mods' quests and Royalty's letters. Rimfolk's share is a little over half at the defaults
  (1.8 a day) and about two fifths in the player's game (1.6). The council's questions are at the defaults' own target
  ("about one question every two days or fewer"): 0.50 by the simulator, 0.52 in the save. So no kind of Rimfolk's was
  thinned and no gap was changed; what came on top of a fight now waits for it to end (below).
- **The event density does what it says.** The everyday events come a quarter more often for every storyteller (about a
  third since 3 December 2026), the threats
  as the game has them; Randy's pool keeps its threats at the game's rate exactly (0.16 a day either way). Rimfolk's events
  ride in the everyday pool and so rise with it, never past half of it.
- **Quiet and busy stretches follow the storyteller.** Rimfolk's questions came on top of a fight about one time in thirteen
  (7.8%), and its events drawn by the storyteller about as often; both now wait for the fight to end, as Rimfolk's own timer
  always did, so a raid's days stay the storyteller's, and the aftermath's question comes once it is over. Rimfolk keeps no
  stretch quiet on purpose: a quiet day (no letter) is rare, 3%, as it was.
- **Rimfolk's events are fewer than the half-share allows.** In the save only one of Rimfolk's events came in 25 days, with
  the storyteller drawing about six of its own everyday events. Their weight is half of the pool, but nine in ten of them ask
  something and wait out the half day after any question, and many need more people, a season or a weather. This is how the
  frame is built (the events record says so on its page) and was left; the player's setting "... and on Rimfolk's own timer
  besides" brings more.
- **The gods' total** is small in letters: about one card in three weeks (0.05 a day). Their doings on the map
  (`docs/review-gods-pace.md`) are mostly not letters.

## Fixed

Most serious first.

1. **A way's named happenings that are threats came by the event density** (`Story/StoryPace.cs`). Old Powers' strange
   threats (a mass insanity, an infestation, the darkness, a death pall, the blood rain, the chanters) and Rise and Fall's
   troubles are drawn from a way's own list (`StorytellerCompProperties_WayPicks`), which StoryPace scaled as everyday
   events, so they came a quarter more often at the default pace while the threat density said "as the game has it". By the
   storytellers' simulator at the default pace, Old Powers' big threats came to 8.5 a year against the classic's 8.0 (6%
   above, past the 5% the ways are held to). Now a way's list is read as a pool of its own, as Randy's is: each pick a threat
   or not by its event's category, its days between draws set so the threats come by the threat density and the rest by the
   event density (`StoryPaceMath.MixedMtb`, `MixedWeight`, `ThreatShare`). After: Old Powers at 8.2 a year, within the
   classic pace and its 5%.
2. **Rimfolk's events drawn by the storyteller came on top of a fight** (`Happenings/IncidentWorker_Happening.cs`). The own
   timer always waited while a threat was on the home's map, but with the storyteller drawing Rimfolk's events (the default)
   a stranger at the gate or a question could come in the middle of a raid. Now an event's chance is nothing while a threat
   is on (the storyteller's draw then takes one of the game's own), and the events record notes the day ("drawfight"). Help
   in a fight, the one event that comes because of the fight (fired by the camps' timer, now and then drawn), still may.
3. **A high danger rating from hostiles that keep away held the map in danger** (`Lean/MapFacts.cs`, `MapFactsMath.Danger`).
   0.343.0 read the game's low rating as none when the only hostiles keep away, but kept high. The game rates high by a
   group's strength alone (past 400 combat power) however far off it keeps, and for anyone of the colony hurt in the last
   seconds while they are there: a pack of drones wandering at the map's edge strong enough would still have kept every quiet
   thing waiting, the case of 28 November in a larger form. Now high with nothing coming for the colony is none too; a high
   rating looks at the threat again when its "no" is older than the game's own rating (100 ticks), so a raid that has just
   come counts at once. Prisoners, held entities and caged animals are the game's own test's (not spawned, or not active
   threats), and another map's threat was never read for this one (every reading takes its own map).
4. **A raised count could not fit its days** (`StoryPaceMath.Spacing`). A cycle keeps its events a few days apart
   (`minSpacingDays`) and the game's own rule is that the spacing times its most events stays within nine tenths of its days
   on. StoryPace raised the count and kept the spacing, so above a threat density of about 1.09 the classic big-threat cycle
   (1.9 days apart, one or two in 4.6 days) broke the rule, and at an event density of 2 the traders (six days apart, ten a
   year) could not all come. Now a part keeps its own spacing while the raised count still fits and comes just close enough
   together that it does otherwise (the big threats at x1.25: 1.66 days apart; the traders at x2: 5.4). At the defaults
   nothing moves: the threats are at x1 and every everyday part still fits.

## Improved

- **The council's questions wait out a fight at the colony** (`Dilemmas/Dilemmas.cs`), as the camps and the world events
  already did: the schedule's next question, a question of the season and a raid's aftermath come the first hour the
  fight is over; the events record says on which days they waited ("askfight"). The Almanac's page on the events and the
  record says both.
- **The events record says the storyteller's pace** ("The storyteller's everyday events come at 125% of the game's own pace
  and its threats at 100%"), under how Rimfolk's events come, so the setting can be checked where the player looks.
- **A dev action, "Storyteller's pace: every part now (log)"**, lists the storyteller's parts with their own pace and the pace
  now (days between, counts, spacing, a pool's weights, a way's named threats), or that a part is left as it is.
- **The storytellers' simulator at the pace** (`--pace`, `--pace-before`) and the estimator `Tools/Balance/story_pace.py`,
  with a save's letters read by kind.

## Checked and found sound

- **The densities are applied once.** Every part is read once, at startup, with its own value kept; each apply (startup, the
  settings window closing, a preset or a reset in it) sets each part from its own value, so nothing compounds. A storyteller
  changed in a game builds its parts from the same scaled defs; nothing is saved, so a load changes nothing. A comp shared by
  two storytellers is read twice and set twice from the same own value.
- **What is left as it is**: the sicknesses (the land's, the difficulty's), the land's own events (`CategoryIndividualMTBByBiome`),
  the ship parts, the intro and the triggered events, as 0.343.0 meant; the gods' four incidents (no chance of their own).
- **Every way's lever is read** (all 24, `StoryDirection.Factor` and `HappeningFactor`): none does nothing.
- **The raids' reasons** pick only from peoples that could come anyway, never past 85% of the raids.
- **Nothing grows without end**: a colonist's standing keeps eight reasons and a month of grants, its asked wishes one each;
  the causes are pushed and popped in `using` only (108 of them); the events record keeps 30 days and 200 lines.
- **The quest guard** withdraws a quest whose name or description came out unresolved before it is offered; the save's
  "ERR: Shelter for [lodgerIndef]" came before the guard was built.
- **No pass runs heavily**: the half-share cap is worked out once a day per pool, the threat flag once per 250 ticks per map,
  the quest places once per quest kind; the record's hook does two small reads per event fired.

## Looked at and left

- **Thinning Rimfolk's share.** The total is a few a day and the questions at their target; the player has asked for more
  events, not fewer. A question gap of a day instead of half a day was tried in the simulator: questions 0.56 to 0.53 a day,
  letters up a little (a world event's start told instead of asked); not worth the longer waits.
- **Counting the game's letters toward Rimfolk's daily letters** (the setting "letters a day") would change what that
  setting means; left.
- **The slow speeds** (`SlowTime.cs`) and the walking pace (`Pace.cs`, `PaceVisit.cs`) are about time and walking, not the
  storyteller; nothing to change.

## Not tried in the game

Nothing of this was seen in the game. To look at: the dev action "Storyteller's pace: every part now (log)" with Old Powers
(its strange threats listed among the named happenings, their days between about 37 to 40, as written 40, instead of the 32
before; 40 when the psychic drone counts as a threat too) and with Cassandra at a
threat density of 150% (the big-threat cycle 1.38 days apart); a raid with a council question due (it should come the hour
the raid is over, and the record's "held back" list should name the day); and a pack of hostile drones at the map's edge
strong enough to rate high (the colony's quiet things should go on).
